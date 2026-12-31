using Robust.Shared.ComponentTrees;
using Robust.Shared.Physics;

namespace Content.Shared._DV.ComponentTrees;

/// <summary>
/// Gives every new occluder tree (one per map and per grid, on both sides) the minimum capacity instead of 256.
/// Same reasoning as <see cref="Physics.BroadphaseTreeCapacitySystem"/>: trees allocate 2 * capacity - 1 nodes up front.
/// This is a content-side copy of RobustToolbox #7206 (v296.0.0), delete it once the engine is at or past that.
/// </summary>
public sealed partial class OccluderTreeCapacitySystem : EntitySystem
{
    [Dependency] private EntityQuery<OccluderTreeComponent> _treeQuery;

    public override void Initialize()
    {
        base.Initialize();

        // the engine owns the directed ComponentAdd for trees, so hook the same broadcasts it uses to add them
        SubscribeLocalEvent<MapCreatedEvent>(OnMapCreated, after: [typeof(OccluderSystem)]);
        SubscribeLocalEvent<GridInitializeEvent>(OnGridInit, after: [typeof(OccluderSystem)]);
    }

    private void OnMapCreated(MapCreatedEvent ev)
    {
        ShrinkTree(ev.Uid);
    }

    private void OnGridInit(GridInitializeEvent ev)
    {
        ShrinkTree(ev.EntityUid);
    }

    private void ShrinkTree(EntityUid uid)
    {
        // only ever swap empty trees, anything already in them would be lost
        if (_treeQuery.TryComp(uid, out var comp) && comp.Tree.Count == 0)
            comp.Tree = new DynamicTree<ComponentTreeEntry<OccluderComponent>>(ExtractAabb, capacity: DynamicTree.MinimumCapacity);
    }

    /// <summary>
    /// Same as the engine's protected OccluderSystem.ExtractAabb.
    /// </summary>
    private static Box2 ExtractAabb(in ComponentTreeEntry<OccluderComponent> entry)
    {
        var box = entry.Component.BoundingBox;
        return box.Translated(entry.Transform.LocalPosition);
    }
}
