using Content.Shared.Instruments;
using Content.Shared.UserInterface;

namespace Content.Shared._DV.Instruments;

public sealed partial class InstrumentVisualsSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    [SubscribeLocalEvent]
    private void OnUIClosed(Entity<InstrumentVisualsComponent> ent, ref BoundUIClosedEvent args)
    {
        if (args.UiKey is not InstrumentUiKey)
            return;

        _appearance.SetData(ent, InstrumentVisuals.Playing, false);
    }

    [SubscribeLocalEvent]
    private void OnUIOpened(Entity<InstrumentVisualsComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (args.UiKey is not InstrumentUiKey)
            return;

        _appearance.SetData(ent, InstrumentVisuals.Playing, true);
    }
}
