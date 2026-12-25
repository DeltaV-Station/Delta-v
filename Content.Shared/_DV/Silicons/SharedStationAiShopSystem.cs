using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage.Components;
using Content.Shared.Light.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Shared._DV.Silicons;

public abstract partial class SharedStationAiShopSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<StationAiShopComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent, ref ent.Comp.ShopAction, ent.Comp.ShopActionId);
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<StationAiShopComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.ShopAction);
    }

    [SubscribeLocalEvent]
    private void OnRgbLighting(Entity<StationAiShopComponent> ent, ref StationAiRgbLightingActionEvent args)
    {
        if (!RemComp<RgbLightControllerComponent>(args.Target))
            AddComp<RgbLightControllerComponent>(args.Target);

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnPlaySound(Entity<StationAiShopComponent> ent, ref StationAiPlaySoundActionEvent args)
    {
        _audio.PlayPredicted(args.Sound, args.Target, ent);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnHealthChange(Entity<StationAiShopComponent> ent, ref StationAiHealthChangeActionEvent args)
    {
        _damage.TryChangeDamage(args.Target, args.Damage, origin: ent);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnHolopointer(Entity<StationAiShopComponent> ent, ref StationAiSpawnEntityActionEvent args)
    {
        if (!_timing.IsFirstTimePredicted)
            return;

        Spawn(args.EntityAction, args.Target);
        args.Handled = true;
    }
}
