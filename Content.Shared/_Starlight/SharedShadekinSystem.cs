using System.Collections.Frozen;
using System.Numerics;
using Content.Shared._DV.Body.Components;
using Content.Shared._Goobstation.Flashbang;
using Content.Shared._Goobstation.Overlays;
using Content.Shared._Starlight.Flash.Components;
using Content.Shared.Alert;
using Content.Shared.Body.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Flash;
using Content.Shared.Light.Components;
using Content.Shared.Mobs;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared._Starlight;

public abstract partial class SharedShadekinSystem : EntitySystem
{
    [Dependency] protected EntityLookupSystem Lookup = default!;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private SharedFlashSystem _flashSystem = default!;
    [Dependency] private OccluderSystem _occluder = default!;

    [Dependency] private EntityQuery<RotatingLightComponent> _rotatingLights = default!;

    /// <summary>
    /// How far around a shadekin we look for lights. A light can only matter if its own Radius reaches us,
    /// so this should be the biggest Radius of any light that can exist in-game. This query is by far the most
    /// expensive thing in this system (it scales with the number of ENTITIES in the circle, not lights),
    /// so don't leave it bigger than it needs to be.
    /// </summary>
    protected const float MaxLightRange = 15f;

    /// <summary>
    ///     How close a shadekin can get to a lamp before we just add the full power of the light to it.
    /// </summary>
    protected const float MinLightAttenuationRange = 0.5f;

    /// <summary>
    ///     <see cref="MinLightAttenuationRange"/>, but squared.
    /// </summary>
    protected const float MinLightAttenuationRangeSquared = MinLightAttenuationRange * MinLightAttenuationRange;

    /// <summary>
    ///     Simple struct for defining a masked light cone.
    /// </summary>
    /// <param name="Direction">The angle which the cone is facing</param>
    /// <param name="InnerWidth">The arc angle which emits full energy</param>
    /// <param name="OuterWidth">the arc angle which emits zero energy</param>
    private readonly record struct LightCone(Angle Direction, Angle InnerWidth, Angle OuterWidth);

    private static readonly FrozenDictionary<string, LightCone[]> LightMasks = new Dictionary<string, LightCone[]>
    {
        ["/Textures/Effects/LightMasks/cone.png"] =
        [
            new(Angle.Zero, Math.PI / 6.0, Math.PI / 3.0),
        ],

        ["/Textures/Effects/LightMasks/double_cone.png"] =
        [
            new(Angle.Zero, Math.PI / 6.0,  Math.PI / 3.0),
            new(Math.PI, Math.PI / 6.0,  Math.PI / 3.0),
        ],
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ShadekinComponent, ComponentStartup>(OnInit);
        SubscribeLocalEvent<ShadekinComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovementSpeedModifiers);
        SubscribeLocalEvent<ShadekinComponent, AfterFlashedEvent>(OnShadekinFlashed); // Delta V - Prevent Chain Flashing
        SubscribeLocalEvent<ShadekinComponent, FlashDurationMultiplierEvent>(GetFlashModifier); // Delta V - Flash Modifier to Shadekin

        SubscribeLocalEvent<ShadekinComponent, ShadekinExposureChangedEvent>(OnShadekinExposureChanged);
    }

    protected virtual void OnInit(EntityUid uid, ShadekinComponent component, ComponentStartup args)
    {
        // Spread shadekin across the cooldown window instead of all of them hitting the same tick
        // they all spawn together at roundstart and would otherwise stay in lockstep forever
        component.NextUpdate = _timing.CurTime + _random.Next(component.UpdateCooldown);
        Dirty(uid, component);

        UpdateAlert(uid, component, (short)component.CurrentState);
        RemComp<InternalsComponent>(uid);
        RemComp<AffectedByCPRComponent>(uid); // No lungs = no CPR
    }

    public void UpdateAlert(EntityUid uid, ShadekinComponent component, short state)
    {
        _alerts.ShowAlert(uid, component.ShadekinAlert, state);
    }

    protected abstract IEnumerable<Entity<SharedPointLightComponent>> GetValidLightsAt(MapId map, Vector2 position);

    /// <summary>
    /// Return an illumination float value with is how many "energy" of light is hitting our ent.
    /// </summary>
    public float GetLightExposure(EntityUid uid) => GetLightExposure(uid, float.PositiveInfinity);

    /// <summary>
    /// Same as <see cref="GetLightExposure(EntityUid)"/>, but stops summing lights as soon as the total reaches
    /// <paramref name="stopAt"/>. The returned value is then only guaranteed to be >= stopAt, not exact.
    /// Use it when you only care about thresholds (like <see cref="Update"/> does).
    /// </summary>
    public float GetLightExposure(EntityUid uid, float stopAt)
    {
        // only need to resolve this once
        var targetXform = Transform(uid);
        var mapId = targetXform.MapID;
        if (mapId == MapId.Nullspace)
            return 0f;

        var targetPos = _transform.GetWorldPosition(targetXform);
        var targetCoords = new MapCoordinates(targetPos, mapId);

        var illumination = 0f;

        foreach (var light in GetValidLightsAt(mapId, targetPos))
        {
            var comp = light.Comp;

            var (originPos, lightRot) = _transform.GetWorldPositionRotation(Transform(light));

            var distSq = Vector2.DistanceSquared(originPos, targetPos);
            if (distSq < MinLightAttenuationRangeSquared)
            {
                illumination += comp.Energy;

                if (illumination >= stopAt)
                    break;

                continue;
            }

            var radSq = comp.Radius * comp.Radius;
            if (distSq >= radSq)
                continue;

            var ratio = distSq * (1f / radSq);
            var attenuation = 1f - ratio * ratio;
            var energy = comp.Energy * attenuation * attenuation;
            if (energy <= 0.01f)
                continue;

            if (   comp.MaskPath is { } maskPath
                && LightMasks.TryGetValue(maskPath, out var cones) // no approximation of the cone, so treat it as point
                && !_rotatingLights.HasComp(light)) // rotating lights only rotate on the client, so treat it as point
            {
                // everything above didn't need to know the exact rotation of the light comp
                // but the mask gets rotated, so we do need to know.
                lightRot = (lightRot + light.Comp.Rotation).Reduced();

                var maskPos = originPos + lightRot.RotateVec(comp.Offset);
                var angleToTarget = (-lightRot).RotateVec(targetPos - maskPos).ToWorldAngle();

                // target parented under the light itself -> treat as dead ahead
                if (_transform.ContainsEntity(light.Owner, uid))
                    angleToTarget = Angle.Zero;

                energy = GetMaskedEnergy(cones, angleToTarget, energy);
            }

            if (energy <= 0f)
                continue;

            if (!_occluder.InRangeUnoccluded(new MapCoordinates(originPos, mapId), targetCoords, comp.Radius, ignoreTouching: true))
                continue;

            illumination += energy;

            if (illumination >= stopAt)
                break;
        }

        return illumination;
    }

    private static float GetMaskedEnergy(LightCone[] cones, Angle angleToTarget, float energy)
    {
        var best = 0f;
        foreach (var cone in cones)
        {
            // Angle.ShortestDistance handles negative angles better than just comparing signed angles
            var diff = Math.Abs(Angle.ShortestDistance(angleToTarget, cone.Direction).Theta);

            if (diff >= cone.OuterWidth)
                continue;

            float coneLight;
            if (diff > cone.InnerWidth && diff < cone.OuterWidth)
            {
                var falloffRange = cone.OuterWidth - cone.InnerWidth;
                var angleAttenuation = (float)((cone.OuterWidth.Theta - diff) / falloffRange);
                coneLight = energy * angleAttenuation;
            }
            else
                coneLight = energy;

            best = MathF.Max(best, coneLight);
        }

        return best;
    }

    private void SetPassiveBuff(EntityUid uid, ShadekinState state)
    {
        if (!TryComp<PassiveDamageComponent>(uid, out var passive))
            return;

        if (state == ShadekinState.Extreme || state == ShadekinState.Annoying || state == ShadekinState.High)
        {
            // passive.DamageCap = 1;
        }
        else if (state == ShadekinState.Low)
        {
            // passive.DamageCap = 20;
            passive.AllowedStates.Clear();
            passive.AllowedStates.Add(MobState.Alive);
            passive.Interval = 1f;
        }
        else if (state != ShadekinState.Dark)
        {
            // passive.DamageCap = 0;
            passive.AllowedStates.Clear();
            passive.AllowedStates.Add(MobState.Alive);
            passive.AllowedStates.Add(MobState.Critical);
            passive.AllowedStates.Add(MobState.Dead);
            passive.Interval = 0.5f;
        }
    }

    private void ToggleNightVision(EntityUid uid, ShadekinState state)
    {
        if (state == ShadekinState.Dark)
        {
            var nightVisionComponent = EnsureComp<NightVisionComponent>(uid);
            nightVisionComponent.Color =  Color.FromHex("#808080"); // Delta V - Change Night Vision Color
            Dirty(uid, nightVisionComponent);
        }
        else
        {
            if (TryComp<NightVisionComponent>(uid, out var nightVision) &&  nightVision.IsActive)
                _flashSystem.Flash(uid, uid, uid, TimeSpan.FromSeconds(0.5 * (int)state), 0.5f);
            RemComp<NightVisionComponent>(uid);
        }
    }

    private void ApplyLightDamage(EntityUid uid, float dmg)
    {
        var damage = new DamageSpecifier();
        damage.DamageDict.Add("Heat", dmg);
        _damageable.TryChangeDamage(uid, damage, true, false);

    }

    private void OnRefreshMovementSpeedModifiers(EntityUid uid, ShadekinComponent component, RefreshMovementSpeedModifiersEvent args)
    {
        if (component.CurrentState == ShadekinState.Low || component.CurrentState == ShadekinState.Annoying ||
                component.CurrentState == ShadekinState.Dark || component.CurrentState == ShadekinState.Invalid)
            return;

        if (!TryComp<MovementSpeedModifierComponent>(uid, out var movement))
            return;

        var sprintDif = movement.BaseWalkSpeed / movement.BaseSprintSpeed;
        args.ModifySpeed(1f, sprintDif);
    }


    private static ShadekinState GetStateByThreshold(ShadekinComponent component, float lightExposure)
    {
        var returnState = ShadekinState.Dark;
        var best = float.NegativeInfinity;

        foreach (var (threshold, shadekinState) in component.Thresholds)
        {
            if (threshold <= lightExposure && threshold >= best)
            {
                best = (float) threshold;
                returnState = shadekinState;
            }
        }

        return returnState;
    }

    /// <summary>
    /// Once exposure reaches the highest threshold the state can't get any higher, so we can stop summing lights.
    /// </summary>
    private static float GetTopThreshold(ShadekinComponent component)
    {
        var top = float.NegativeInfinity;

        foreach (var (threshold, _) in component.Thresholds)
        {
            if (threshold > top)
                top = (float) threshold;
        }

        return float.IsNegativeInfinity(top) ? float.PositiveInfinity : top;
    }

    // Delta V - Begin Shadekin Flash Changes
    private void GetFlashModifier(EntityUid uid, ShadekinComponent comp, FlashDurationMultiplierEvent args)
    {
        if (!TryComp<FlashModifierComponent>(uid, out var flashModifier))
            return;

        args.Multiplier = flashModifier.Modifier;
    }

    private void OnShadekinFlashed(EntityUid uid, ShadekinComponent comp, AfterFlashedEvent ev)
    {
        RemComp<NightVisionComponent>(uid);
    }
    // Delta V - End

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<ShadekinComponent>();
        var now = _timing.CurTime;

        while (query.MoveNext(out var uid, out var component))
        {
            if (now < component.NextUpdate)
                continue;

            component.NextUpdate = now + component.UpdateCooldown;
            Dirty(uid, component);

            var lightExposure = 0f;

            if (!_container.IsEntityInContainer(uid))
                lightExposure = GetLightExposure(uid, GetTopThreshold(component));

            var newState = GetStateByThreshold(component, lightExposure);

            if (component.CurrentState != newState)
            {
                component.CurrentState = newState;
                Dirty(uid, component);

                var ev = new ShadekinExposureChangedEvent();
                RaiseLocalEvent(uid, ref ev);
            }

            if (component.CurrentState == ShadekinState.Extreme)
                ApplyLightDamage(uid, 5);
        }
    }

    private void OnShadekinExposureChanged(EntityUid uid, ShadekinComponent component, ref ShadekinExposureChangedEvent _)
    {
        UpdateAlert(uid, component, (short)component.CurrentState);

        SetPassiveBuff(uid, component.CurrentState);
        ToggleNightVision(uid, component.CurrentState);

        _speed.RefreshMovementSpeedModifiers(uid);
    }
}
