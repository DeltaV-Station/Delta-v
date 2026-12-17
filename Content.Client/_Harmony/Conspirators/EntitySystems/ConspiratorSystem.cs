using Content.Shared._Harmony.Conspirators.Components;
using Content.Shared._Harmony.Conspirators.EntitySystems;
using Content.Shared.Antag;
using Content.Shared.Ghost; // DeltaV
using Content.Shared.StatusIcon.Components;
using Robust.Client.Player;

namespace Content.Client._Harmony.Conspirators.EntitySystems;

public sealed partial class ConspiratorSystem : SharedConspiratorSystem
{
    [Dependency] private IPlayerManager _playerManager = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConspiratorComponent, GetStatusIconsEvent>(OnConspiratorGetIcons);
    }

    private void OnConspiratorGetIcons(Entity<ConspiratorComponent> entity, ref GetStatusIconsEvent args)
    {
        if (_playerManager.LocalSession?.AttachedEntity is { } playerEntity)
        {
            if (!HasComp<ShowAntagIconsComponent>(playerEntity) &&
                !HasComp<ConspiratorComponent>(playerEntity) &&
                !HasComp<GhostComponent>(playerEntity)) // DeltaV - add GhostComponent
                return;
        }

        if (ProtoMan.TryIndex(entity.Comp.ConspiratorIcon, out var iconPrototype))
            args.StatusIcons.Add(iconPrototype);
    }
}
