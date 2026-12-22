using Content.Shared.Examine;

namespace Content.Shared._DV.Construction;

public sealed partial class UpgradedMachineSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnExamined(Entity<UpgradedMachineComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        args.PushMarkup(Loc.GetString(ent.Comp.Upgrade));
    }
}
