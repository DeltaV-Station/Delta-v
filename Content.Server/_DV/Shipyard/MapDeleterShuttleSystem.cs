using Content.Server.Shuttles.Events;

namespace Content.Server._DV.Shipyard;

public sealed partial class MapDeleterShuttleSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnFTLStarted(Entity<MapDeleterShuttleComponent> ent, ref FTLStartedEvent args)
    {
        if (ent.Comp.Enabled)
            Del(args.FromMapUid);
        RemComp<MapDeleterShuttleComponent>(ent); // prevent the shuttle becoming a WMD
    }

    public void Enable(EntityUid shuttle)
    {
        EnsureComp<MapDeleterShuttleComponent>(shuttle).Enabled = true;
    }
}
