using Content.Shared.Weapons.Ranged.Events;
using Content.Shared._DV.Weapons.Ranged.Components;

namespace Content.Shared._DV.Weapons.Ranged.Systems;

public sealed partial class GunAccuracyModifierSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnGunRefreshModifiers(Entity<PlayerAccuracyModifierComponent> ent, ref GunRefreshModifiersEvent args)
    {
        var maxSpread = MathHelper.DegreesToRadians(ent.Comp.MaxSpreadAngle);
        args.MinAngle = Math.Clamp(args.MinAngle * ent.Comp.SpreadMultiplier, 0f, maxSpread);
        args.MaxAngle = Math.Clamp(args.MaxAngle * ent.Comp.SpreadMultiplier, 0f, maxSpread);

        args.AngleIncrease *= ent.Comp.SpreadMultiplier;
    }
}
