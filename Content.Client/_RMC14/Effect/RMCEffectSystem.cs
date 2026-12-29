using Content.Shared._RMC14.Effect;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._RMC14.Effect;

public sealed partial class RMCEffectSystem : SharedRMCEffectSystem
{
    // Most effects are pretty large and flashy so we're dividing the opacity of the parent by 3 before applying it to the effect.
    private const int OpacityDivider = 3;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private EntityQuery<SpriteComponent> _spriteQuery;

    public override void FrameUpdate(float frameTime)
    {
        var time = _timing.CurTime;
        var query = EntityQueryEnumerator<EffectAlphaAnimationComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var effect, out var sprite))
        {
            if (effect.SpawnedAt is not { } spawned)
                continue;

            var alpha = MathHelper.Lerp((spawned + effect.Delay).TotalSeconds, spawned.TotalSeconds, time.TotalSeconds);
            _sprite.SetColor((uid, sprite), sprite.Color.WithAlpha((float) alpha));
        }

        var query2 = EntityQueryEnumerator<RMCEffectComponent>();
        while (query2.MoveNext(out var uid, out var effect))
        {
            var parent = Transform(uid).ParentUid;

            if (!_spriteQuery.TryComp(parent, out var parentSprite))
                continue;

            if (!_spriteQuery.TryComp(uid, out var sprite))
                continue;

            // Only apply the reduced opacity to the effect if the parent's opacity is < 1.
            if (sprite.Color.A < 1)
                _sprite.SetColor((uid, sprite), sprite.Color.WithAlpha(parentSprite.Color.A / OpacityDivider));
        }
    }
}
