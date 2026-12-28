using Content.Server._Harmony.Objectives.Components;
using Content.Shared.Objectives.Components;

namespace Content.Server._Harmony.Objectives.Systems;

public sealed partial class NoCompletionObjectiveSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnGetProgress(Entity<NoCompletionObjectiveComponent> entity, ref ObjectiveGetProgressEvent args)
    {
        args.Progress = 0f;
    }
}
