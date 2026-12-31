using Content.Shared.Abilities.Psionics;
using Content.Server.Objectives.Components;
using Content.Shared._DV.Psionics.Components;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;

namespace Content.Server.Objectives.Systems;

public sealed partial class BecomePsionicConditionSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnGetProgress(Entity<BecomePsionicConditionComponent> ent, ref ObjectiveGetProgressEvent args)
    {
        args.Progress = GetProgress(args.Mind);
    }

    private float GetProgress(MindComponent mind)
    {
        return HasComp<PsionicComponent>(mind.OwnedEntity) ? 1 : 0;
    }
}
