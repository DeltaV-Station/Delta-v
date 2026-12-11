using Content.Server._DV.Objectives.Components;
using Content.Shared.Objectives.Components;
using Content.Shared.Roles.Components;

namespace Content.Server._DV.Objectives.Systems;

/// <summary>
/// Handles checking the job blacklist for this objective.
/// </summary>
public sealed class NotJobsRequirementSystem : EntitySystem
{
    [Dependency] private readonly EntityQuery<MindRoleComponent> _query = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NotJobsRequirementComponent, RequirementCheckEvent>(OnCheck);
    }

    private void OnCheck(Entity<NotJobsRequirementComponent> ent, ref RequirementCheckEvent args)
    {
        if (args.Cancelled)
            return;

        foreach (var forbidJob in ent.Comp.Jobs)
        {
            foreach (var roleId in args.Mind.MindRoleContainer.ContainedEntities)
            {
                if (_query.CompOrNull(roleId)?.JobPrototype == forbidJob)
                    args.Cancelled = true;
            }
        }
    }
}
