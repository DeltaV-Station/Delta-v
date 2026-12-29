using Robust.Shared.Physics;
using Robust.Shared.Physics.BroadPhase;

namespace Content.Shared._DV.Physics;

/// <summary>
/// Gives every new broadphase (one per map and per grid) minimum-capacity trees instead of the engine default of 256.
/// RobustToolbox #6651 made each tree allocate 2 * capacity - 1 nodes up front, which roughly doubled the memory of every
/// empty map and grid and made the spawn-every-prototype integration tests run CI out of memory.
/// This is a content-side copy of RobustToolbox #7206 (v296.0.0), delete it once the engine is at or past that.
/// </summary>
public sealed partial class BroadphaseTreeCapacitySystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityQuery<BroadphaseComponent> _broadphaseQuery;
    [Dependency] private EntityQuery<TransformComponent> _xformQuery;

    public override void Initialize()
    {
        base.Initialize();

        // the engine owns the directed ComponentAdd for broadphases, so hook the same broadcasts it uses to add them
        // and run after it, while the trees are still empty
        SubscribeLocalEvent<MapCreatedEvent>(OnMapCreated, after: [typeof(EntityLookupSystem)]);
        SubscribeLocalEvent<GridAddEvent>(OnGridAdd, after: [typeof(EntityLookupSystem)]);
    }

    private void OnMapCreated(MapCreatedEvent ev)
    {
        ShrinkTrees(ev.Uid);
    }

    private void OnGridAdd(GridAddEvent ev)
    {
        ShrinkTrees(ev.EntityUid);
    }

    private void ShrinkTrees(EntityUid uid)
    {
        if (!_broadphaseQuery.TryComp(uid, out var comp))
            return;

        // only ever swap empty trees, anything already in them would be lost
        if (comp.DynamicTree.Count == 0)
            comp.DynamicTree = new DynamicTreeBroadPhase(DynamicTree.MinimumCapacity);

        if (comp.StaticTree.Count == 0)
            comp.StaticTree = new DynamicTreeBroadPhase(DynamicTree.MinimumCapacity);

        if (comp.SundriesTree is { Count: 0 })
        {
            comp.SundriesTree = new DynamicTree<EntityUid>(
                (in value) => GetTreeAabb(value, uid),
                capacity: DynamicTree.MinimumCapacity);
        }

        if (comp.StaticSundriesTree is { Count: 0 })
        {
            comp.StaticSundriesTree = new DynamicTree<EntityUid>(
                (in value) => GetTreeAabb(value, uid),
                capacity: DynamicTree.MinimumCapacity);
        }
    }

    /// <summary>
    /// Same as the engine's private EntityLookupSystem.GetTreeAABB, which the sundries trees use to place entities.
    /// </summary>
    private Box2 GetTreeAabb(EntityUid entity, EntityUid tree)
    {
        if (!_xformQuery.TryComp(entity, out var xform))
        {
            Log.Error($"Entity tree contains a deleted entity? Tree: {ToPrettyString(tree)}, entity: {entity}");
            return default;
        }

        if (xform.ParentUid == tree)
            return _lookup.GetAABBNoContainer(entity, xform.LocalPosition, xform.LocalRotation);

        if (!_xformQuery.TryComp(tree, out var treeXform))
        {
            Log.Error($"Entity tree has no transform? Tree Uid: {tree}");
            return default;
        }

        return _transform.GetInvWorldMatrix(treeXform).TransformBox(_lookup.GetWorldAABB(entity, xform));
    }
}
