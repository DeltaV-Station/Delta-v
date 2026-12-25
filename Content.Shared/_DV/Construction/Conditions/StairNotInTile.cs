
using Content.Shared._DV.Construction.Components;
using Content.Shared.Construction;
using Content.Shared.Construction.Conditions;
using JetBrains.Annotations;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Map;

namespace Content.Shared._DV.Construction.Conditions;

[UsedImplicitly]
[DataDefinition]
public sealed partial class StairNotInTile : IConstructionCondition
{
    public bool Condition(EntityUid user, EntityCoordinates location, Direction direction)
    {
        var entMan = IoCManager.Resolve<IEntityManager>();

        var query = entMan.EntityQueryEnumerator<StairComponent, TransformComponent>();

        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid == location.EntityId &&
                xform.LocalPosition.EqualsApprox(location.Position))
                return false;
        }

        return true;
    }

    public ConstructionGuideEntry GenerateGuideEntry()
    {
        return new ConstructionGuideEntry
        {
            Localization = "construction-step-condition-stair-not-in-tile",
        };
    }
}
