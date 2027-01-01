using Content.Shared.Actions;
using Content.Shared.PDA;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;

namespace Content.Shared._DV.Silicon;

public sealed partial class SiliconPdaScreenSystem : EntitySystem
{
    [Dependency] private SharedUserInterfaceSystem _userInterface = default!;

    [SubscribeLocalEvent]
    private void OnTogglePdaScreen(Entity<PdaComponent> ent, ref TogglePdaScreenEvent args)
    {
        if (args.Handled || !TryComp<ActorComponent>(ent, out var actor))
            return;

        args.Handled = true;

        _userInterface.TryToggleUi(ent.Owner, PdaUiKey.Key, actor.PlayerSession);
    }
}

public sealed partial class TogglePdaScreenEvent : InstantActionEvent;
