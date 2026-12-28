using Content.Shared.Temperature.Systems;
using Content.Shared._DV.Weapons.Hitscan.Components;
using Content.Shared.Weapons.Hitscan.Events;

namespace Content.Shared._DV.Weapons.Hitscan.Systems;

public sealed partial class HitscanTemperatureSystem : EntitySystem
{
    [Dependency] private SharedTemperatureSystem _temp = default!;

    [SubscribeLocalEvent]
    private void OnHitscanHit(Entity<HitscanTemperatureComponent> hitscan, ref HitscanRaycastFiredEvent args)
    {
        if (args.Data.HitEntity == null)
            return;

        _temp.ChangeHeat(args.Data.HitEntity.Value, hitscan.Comp.HeatChange, false);
    }
}
