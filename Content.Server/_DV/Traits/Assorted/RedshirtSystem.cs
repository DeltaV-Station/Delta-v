using Content.Server.Mobs;
using Content.Shared._DV.Traits.Assorted;

namespace Content.Server._DV.Traits.Assorted;

public sealed partial class RedshirtSystem : SharedRedshirtSystem
{

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<RedshirtComponent> ent, ref MapInitEvent args)
    {
        if (TryComp<DeathgaspComponent>(ent, out var deathgasp))
            deathgasp.NeedsCritical = false;
    }
}
