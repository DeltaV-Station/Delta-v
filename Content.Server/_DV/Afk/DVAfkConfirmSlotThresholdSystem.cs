using System.Linq;
using Content.Server.Administration.Managers;
using Content.Server.Afk;
using Content.Server.Afk.Events;
using Content.Shared.CCVar;
using Content.Shared._DV.CCVars;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Player;

namespace Content.Server._DV.Afk;

/// <summary>
/// Only do AFK confirmation if the server is above a certain slot threshold.
/// Avoids nuisance alerts/kicks in the lobby for players waiting for next round, alt tabbed spectators, etc.
/// when the server is not full enough to warrant it.
/// </summary>
public sealed partial class DVAfkConfirmSlotThresholdSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private AfkConfirmSystem _afkConfirmSystem = default!;
    [Dependency] private IAdminManager _adminManager = default!;

    private readonly HashSet<ICommonSession> _pendingAfk = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<AFKEvent>(OnAfk);
        SubscribeLocalEvent<UnAFKEvent>(OnUnAfk);
        _players.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _players.PlayerStatusChanged -= OnPlayerStatusChanged;

        _pendingAfk.Clear();
    }

    private bool IsPlayerCountAboveThreshold()
    {
        var adminsCountForMaxPlayers = _cfg.GetCVar(CCVars.AdminsCountForMaxPlayers);
        var slotRatio = _cfg.GetCVar(DCCVars.AfkSlotRatio);
        var maxPlayers = _cfg.GetCVar(CCVars.SoftMaxPlayers);
        var playerCount = (float) _players.PlayerCount;

        if (slotRatio <= 0f)
            return true;

        if (slotRatio >= 1f)
            return false;

        if (!adminsCountForMaxPlayers)
            playerCount -= _adminManager.ActiveAdmins.Count();

        if (maxPlayers <= 0)
            return true;

        var currentRatio = Math.Clamp(playerCount / maxPlayers, 0f, 1f);

        return currentRatio > slotRatio;
    }

    private void OnPlayerStatusChanged(object? _, SessionStatusEventArgs args)
    {
        if (args.NewStatus == SessionStatus.Disconnected)
        {
            _pendingAfk.Remove(args.Session);
            return;
        }

        // On connect, re-eval
        FlushPendingAfk();
    }

    private void OnAfk(ref AFKEvent ev)
    {
        // Admins always get a confirmation prompt regardless of slot ratio.
        if (IsPlayerCountAboveThreshold() || _adminManager.IsAdmin(ev.Session))
            _afkConfirmSystem.TryStartConfirmation(ev.Session);
        else
            _pendingAfk.Add(ev.Session);
    }

    private void OnUnAfk(ref UnAFKEvent ev)
    {
        _pendingAfk.Remove(ev.Session);
    }

    private void FlushPendingAfk()
    {
        if (_pendingAfk.Count == 0 || !IsPlayerCountAboveThreshold())
            return;

        foreach (var session in _pendingAfk)
        {
            _afkConfirmSystem.TryStartConfirmation(session);
        }

        _pendingAfk.Clear();
    }
}
