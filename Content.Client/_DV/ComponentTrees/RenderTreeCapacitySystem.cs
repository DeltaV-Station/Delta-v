using System.Numerics;
using Robust.Client.ComponentTrees;
using Robust.Client.GameObjects;
using Robust.Shared;
using Robust.Shared.ComponentTrees;
using Robust.Shared.Configuration;
using Robust.Shared.Physics;

namespace Content.Client._DV.ComponentTrees;

/// <summary>
/// Gives every new sprite and light tree (one each per map and per grid) the minimum capacity instead of 1024 and 128.
/// An empty sprite tree is over 100 KB otherwise, which is gigabytes in the spawn-every-prototype integration tests.
/// This is a content-side copy of RobustToolbox #7206 (v296.0.0), delete it once the engine is at or past that.
/// </summary>
public sealed partial class RenderTreeCapacitySystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private EntityQuery<LightTreeComponent> _lightTreeQuery;
    [Dependency] private EntityQuery<SpriteTreeComponent> _spriteTreeQuery;

    private float _maxLightRadius;

    public override void Initialize()
    {
        base.Initialize();

        // the engine owns the directed ComponentAdd for trees, so hook the same broadcasts it uses to add them
        SubscribeLocalEvent<MapCreatedEvent>(OnMapCreated, after: [typeof(SpriteTreeSystem), typeof(LightTreeSystem)]);
        SubscribeLocalEvent<GridInitializeEvent>(OnGridInit, after: [typeof(SpriteTreeSystem), typeof(LightTreeSystem)]);

        Subs.CVar(_cfg, CVars.MaxLightRadius, value => _maxLightRadius = value, true);
    }

    private void OnMapCreated(MapCreatedEvent ev)
    {
        ShrinkTrees(ev.Uid);
    }

    private void OnGridInit(GridInitializeEvent ev)
    {
        ShrinkTrees(ev.EntityUid);
    }

    private void ShrinkTrees(EntityUid uid)
    {
        // only ever swap empty trees, anything already in them would be lost
        if (_spriteTreeQuery.TryComp(uid, out var sprites) && sprites.Tree.Count == 0)
            sprites.Tree = new DynamicTree<ComponentTreeEntry<SpriteComponent>>(ExtractSpriteAabb, capacity: DynamicTree.MinimumCapacity);

        if (_lightTreeQuery.TryComp(uid, out var lights) && lights.Tree.Count == 0)
            lights.Tree = new DynamicTree<ComponentTreeEntry<SharedPointLightComponent>>(ExtractLightAabb, capacity: DynamicTree.MinimumCapacity);
    }

    /// <summary>
    /// Same as the engine's protected SpriteTreeSystem.ExtractAabb.
    /// </summary>
    private Box2 ExtractSpriteAabb(in ComponentTreeEntry<SpriteComponent> entry)
    {
        if (entry.Component.TreeUid is not { } tree)
            return default;

        var (pos, rot) = _transform.GetRelativePositionRotation(entry.Transform, tree);
        return _sprite.CalculateBounds((entry.Uid, entry.Component), pos, rot, default).CalcBoundingBox();
    }

    /// <summary>
    /// Same as the engine's protected SharedLightTreeSystem.ExtractAabb.
    /// </summary>
    private Box2 ExtractLightAabb(in ComponentTreeEntry<SharedPointLightComponent> entry)
    {
        if (entry.Component.TreeUid is not { } tree)
            return default;

        var pos = _transform.GetRelativePosition(entry.Transform, tree);
        var radius = Math.Min(entry.Component.Radius, _maxLightRadius) + entry.Component.Offset.Length();
        var radiusVec = new Vector2(radius, radius);
        return new Box2(pos - radiusVec, pos + radiusVec);
    }
}
