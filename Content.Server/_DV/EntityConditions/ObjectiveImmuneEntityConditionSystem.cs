using Content.Server._DV.Objectives.Components;
using Content.Shared.EntityConditions;
using Content.Shared.Mind;
using Robust.Shared.Prototypes;

namespace Content.Server._DV.EntityConditions;

/// <summary>
/// Returns true if the mind, or the entity it owns, is immune from being an objective target.
/// Use with <c>inverted: true</c> to exclude immune minds from target picking.
/// </summary>
public sealed partial class ObjectiveImmuneEntityConditionSystem : EntityConditionSystem<MindComponent, ObjectiveImmuneCondition>
{
    [Dependency] private EntityQuery<TargetObjectiveImmuneComponent> _immuneQuery;

    protected override void Condition(Entity<MindComponent> entity, ref EntityConditionEvent<ObjectiveImmuneCondition> args)
    {
        args.Result = _immuneQuery.HasComp(entity)
            || entity.Comp.OwnedEntity is { } owned && _immuneQuery.HasComp(owned);
    }
}

/// <inheritdoc cref="ObjectiveImmuneEntityConditionSystem"/>
public sealed partial class ObjectiveImmuneCondition : EntityConditionBase<ObjectiveImmuneCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
    {
        return string.Empty;
    }
}
