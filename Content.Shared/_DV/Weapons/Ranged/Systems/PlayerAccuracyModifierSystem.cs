using Content.Shared.Weapons.Ranged.Events;
using Content.Shared._DV.Weapons.Ranged.Components;
using Robust.Shared.Random;

namespace Content.Shared._DV.Weapons.Ranged.Systems;

public sealed class PlayerAccuracyModifierSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PlayerAccuracyModifierComponent, GunInaccuracyEvent>(OnGunInaccuracyEvent);
    }

    private void OnGunInaccuracyEvent(Entity<PlayerAccuracyModifierComponent> ent, ref GunInaccuracyEvent args)
    {
        var random = _random.NextFloat(-0.5f, 0.5f);
        args.Angle += ent.Comp.MaxSpreadAngle.Theta * random;
    }
}
