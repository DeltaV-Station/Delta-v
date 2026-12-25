using Content.Shared._DV.Clothing.Components;
using Content.Shared.Examine;

namespace Content.Shared._DV.Clothing.Systems;

public abstract partial class SharedShockOnUnequipSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnExamined(Entity<ShockOnUnequipComponent> selfUnremovableClothing, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("shock-on-unequip-examine"));
    }
}
