using System.Numerics;
using Content.Shared._Starlight;
using Content.Server.Body.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Map;

namespace Content.Server._Starlight;

public sealed partial class ServerShadekinSystem : SharedShadekinSystem
{
    /// <summary>
    /// Reused between calls so we don't allocate a fresh HashSet per shadekin per update.
    /// Update() is single threaded and GetLightExposure never re-enters itself, so sharing it is fine.
    /// </summary>
    private readonly HashSet<Entity<PointLightComponent>> _lightBuffer = new();

    protected override IEnumerable<Entity<SharedPointLightComponent>> GetValidLightsAt(MapId map, Vector2 position)
    {
        _lightBuffer.Clear();
        Lookup.GetEntitiesInRange(map, position, MaxLightRange, _lightBuffer, LookupFlags.Uncontained);

        foreach (var (uid, comp) in _lightBuffer)
        {
            if (!comp.Enabled
                || comp.Radius < 1
                || comp.Energy <= 0)
                continue;

            yield return new(uid, comp);
        }

        _lightBuffer.Clear();
    }

    protected override void OnInit(EntityUid uid, ShadekinComponent component, ComponentStartup args)
    {
        base.OnInit(uid, component, args);

        RemComp<RespiratorComponent>(uid);
    }
}
