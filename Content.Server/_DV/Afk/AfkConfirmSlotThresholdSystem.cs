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
public sealed partial class AfkConfirmSlotThresholdSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private AfkConfirmSystem _afkConfirmSystem = default!;
    [Dependency] private IAdminManager _adminManager = default!;

    private bool _adminsCountForMaxPlayers;
    private float _afkSlotRatio;
    private int _softMaxPlayers;

    private readonly HashSet<ICommonSession> _pendingAfk = new();

    public override void Initialize()
    {
        base.Initialize();

        _players.PlayerStatusChanged += OnPlayerStatusChanged;
        Subs.CVar(_cfg, CCVars.AdminsCountForMaxPlayers, OnAdminsCountForMaxPlayersChanged, true);
        Subs.CVar(_cfg, DCCVars.AfkSlotRatio, OnAfkSlotRatioChanged, true);
        Subs.CVar(_cfg, CCVars.SoftMaxPlayers, OnSoftMaxPlayersChanged, true);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _players.PlayerStatusChanged -= OnPlayerStatusChanged;

        _pendingAfk.Clear();
    }

    private void OnAdminsCountForMaxPlayersChanged(bool value)
    {
        _adminsCountForMaxPlayers = value;
        FlushPendingAfk();
    }

    private void OnAfkSlotRatioChanged(float value)
    {
        _afkSlotRatio = value;
        FlushPendingAfk();
    }

    private void OnSoftMaxPlayersChanged(int value)
    {
        _softMaxPlayers = value;
        FlushPendingAfk();
    }

    private bool IsPlayerCountAboveThreshold()
    {
        if (_afkSlotRatio >= 1f)
            return false;

        if (_afkSlotRatio <= 0f || _softMaxPlayers <= 0)
            return true;

        var playerCount = (float) _players.PlayerCount;

        if (!_adminsCountForMaxPlayers)
            playerCount -= _adminManager.ActiveAdmins.Count();

        return playerCount / _softMaxPlayers > _afkSlotRatio;
    }

    private void OnPlayerStatusChanged(object? _, SessionStatusEventArgs args)
    {
        if (args.NewStatus == SessionStatus.Disconnected)
        {
            _pendingAfk.Remove(args.Session);
            return;
        }

        // On connect, re-eval
        if (args.NewStatus == SessionStatus.InGame)
        {
            FlushPendingAfk();
        }
    }

    [SubscribeLocalEvent]
    private void OnAfk(ref AFKEvent ev)
    {
        // Admins always get a confirmation prompt regardless of slot ratio.
        if (IsPlayerCountAboveThreshold() || _adminManager.IsAdmin(ev.Session))
            _afkConfirmSystem.TryStartConfirmation(ev.Session);
        else
            _pendingAfk.Add(ev.Session);
    }

    [SubscribeLocalEvent]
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
