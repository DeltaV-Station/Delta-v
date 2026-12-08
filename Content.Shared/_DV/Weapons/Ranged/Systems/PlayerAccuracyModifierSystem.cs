using Content.Shared._DV.Weapons.Ranged.Components;
using Robust.Shared.Random;

namespace Content.Shared._DV.Weapons.Ranged.Systems;

public sealed partial class PlayerAccuracyModifierSystem : EntitySystem
{
    [Dependency] private IRobustRandom _random = default!;


    [SubscribeLocalEvent]
    public void OnGunInaccuracyEvent(Entity<PlayerAccuracyModifierComponent> ent, ref GunInaccuracyEvent args)
    {
        var random = _random.NextFloat(-0.5f, 0.5f);
        args.Angle += ent.Comp.MaxSpreadAngle.Theta * random;
    }
}
