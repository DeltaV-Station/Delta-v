using Content.Shared._Goobstation.Loudspeaker.Components;
using Content.Shared._Goobstation.Loudspeaker.Events;
using Content.Shared._Goobstation.Speech;
using Content.Shared.Examine;
using Content.Shared.Hands;
using Content.Shared.Inventory.Events;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Utility;

namespace Content.Shared._Goobstation.Loudspeaker.Systems;

public sealed partial class LoudspeakerSystem : EntitySystem // Delta V - renamed for consistency
{

    [Dependency] private SharedAudioSystem _audio = default!; // Delta V - removed readonly due to upstream update.
    [Dependency] private SharedPopupSystem _popup = default!; // Delta V - same

    public override void Initialize()
    {

        base.Initialize();

        SubscribeLocalEvent<LoudspeakerComponent, GotEquippedEvent>(OnEquipped);
        SubscribeLocalEvent<LoudspeakerComponent, GotUnequippedEvent>(OnUnequipped);
        SubscribeLocalEvent<LoudspeakerComponent, GotEquippedHandEvent>(OnEquippedHands);
        SubscribeLocalEvent<LoudspeakerComponent, GotUnequippedHandEvent>(OnUnequippedHands);

        SubscribeLocalEvent<LoudspeakerHolderComponent, GetLoudspeakerEvent>(GetLoudSpeakers);
        SubscribeLocalEvent<LoudspeakerComponent, GetLoudspeakerDataEvent>(OnGetLoudspeakerData);
        SubscribeLocalEvent<LoudspeakerHolderComponent, GetSpeechSoundEvent>(OnGetSpeechSound);

        SubscribeLocalEvent<LoudspeakerComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<LoudspeakerComponent, GetVerbsEvent<AlternativeVerb>>(OnGetVerbs);

    }

    private void OnEquipped(Entity<LoudspeakerComponent> ent, ref GotEquippedEvent args) // Delta V - EntityUid to Entity
    {
        if (!args.SlotFlags.HasFlag(ent.Comp.RequiredSlot))
            return;

        EnsureComp<LoudspeakerHolderComponent>(args.EquipTarget).Loudspeakers.Add(ent); // Delta V - Equipee -> EquipTarget
    }

    private void OnUnequipped(Entity<LoudspeakerComponent> ent, ref GotUnequippedEvent args) // Delta V - EntityUid to Entity
    {
        if (!TryComp<LoudspeakerHolderComponent>(args.EquipTarget, out var holder)) // Delta V - Equipee -> EquipTarget
            return;

        holder.Loudspeakers.Remove(ent);

        DoRemovalCheck(args.EquipTarget, holder); // Delta V - Equipee -> EquipTarget
    }

    private void OnEquippedHands(Entity<LoudspeakerComponent> ent, ref GotEquippedHandEvent args) // Delta V - EntityUid to Entity
    {
        if (!ent.Comp.WorksInHand)
            return;

        EnsureComp<LoudspeakerHolderComponent>(args.User).Loudspeakers.Add(ent);
    }

    private void OnUnequippedHands(Entity<LoudspeakerComponent> ent, ref GotUnequippedHandEvent args) // Delta V - EntityUid to Entity
    {
        if (!TryComp<LoudspeakerHolderComponent>(args.User, out var holder))
            return;

        holder.Loudspeakers.Remove(ent);

        DoRemovalCheck(args.User, holder);
    }

    private void GetLoudSpeakers(Entity<LoudspeakerHolderComponent> ent, ref GetLoudspeakerEvent args)
    {
        args.Loudspeakers = ent.Comp.Loudspeakers;
    }

    private void OnGetLoudspeakerData(Entity<LoudspeakerComponent> ent, ref GetLoudspeakerDataEvent args)
    {
        args.IsActive = ent.Comp.IsActive;

        args.FontSize = ent.Comp.FontSize;
        args.AffectRadio = ent.Comp.AffectRadio;
        args.AffectChat = ent.Comp.AffectChat;
        args.SpeechSounds = ent.Comp.SpeechSounds;
    }

    private void OnGetSpeechSound(Entity<LoudspeakerHolderComponent> ent, ref GetSpeechSoundEvent args)
    {

        foreach (var loudspeaker in ent.Comp.Loudspeakers)
        {
            var speechEv = new GetLoudspeakerDataEvent();
            RaiseLocalEvent(loudspeaker, ref speechEv);

            if (speechEv.SpeechSounds != null)
            {
                args.SpeechSoundProtoId = speechEv.SpeechSounds;
                args.Handled = true; // Delta V - bugfix
                return;
            }

        }
    }

    private void OnExamined(Entity<LoudspeakerComponent> ent, ref ExaminedEvent args)
    {
        var state = ent.Comp.IsActive ? "on" : "off";

        var message = ent.Comp.CanToggle
            ? Loc.GetString("loudspeaker-examine-toggleable", ("state", state))
            : Loc.GetString("loudspeaker-examine-generic");

        args.PushMarkup(message);
    }

    private void OnGetVerbs(Entity<LoudspeakerComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanInteract
            || !ent.Comp.CanToggle)
            return;

        var user = args.User;

        AlternativeVerb toggleLoudspeakerVerb = new()
        {
            Act = () =>
            {
                ToggleLoudspeakerEffect(user, ent);
                ent.Comp.IsActive = !ent.Comp.IsActive;
                Dirty(ent);
            },
            Text = Loc.GetString("loudspeaker-toggle"),
            Icon = new SpriteSpecifier.Rsi(new("/Textures/Effects/text.rsi"), "exclamation"),
        };

        args.Verbs.Add(toggleLoudspeakerVerb);
    }

    // Delta V - Original goob code was duplicated in chat and radio systems, moved here and slightly tweaked to avoid that.
    public int? GetLoudspeakerFontSize(EntityUid messageSource, bool isRadio = false, bool isChat = false)
    {
        int? loudSpeakFont = null;

        var getLoudspeakerEv = new GetLoudspeakerEvent();
        RaiseLocalEvent(messageSource, ref getLoudspeakerEv);

        if (getLoudspeakerEv.Loudspeakers is null)
            return null;

        foreach (var loudspeaker in getLoudspeakerEv.Loudspeakers)
        {
            var loudSpeakerEv = new GetLoudspeakerDataEvent();
            RaiseLocalEvent(loudspeaker, ref loudSpeakerEv);

            if (loudSpeakerEv.IsActive && (isRadio && loudSpeakerEv.AffectRadio || isChat && loudSpeakerEv.AffectChat))
            {
                loudSpeakFont = loudSpeakerEv.FontSize;
                break;
            }
        }

        return loudSpeakFont;
    }

    #region Helper methods

    private void DoRemovalCheck(EntityUid equipee, LoudspeakerHolderComponent comp)
    {
        if (comp.Loudspeakers.Count == 0) // only remove when theres no loudspeakers
        {
            RemComp<LoudspeakerHolderComponent>(equipee);
        }
    }

    private void ToggleLoudspeakerEffect(EntityUid user, Entity<LoudspeakerComponent> loudspeaker)
    {
        var state = !loudspeaker.Comp.IsActive ? "on" : "off";

        _audio.PlayPredicted(loudspeaker.Comp.ToggleSound, user, user);
        _popup.PopupClient(Loc.GetString("loudspeaker-toggle-popup", ("state", state)), user, user);
    }

    #endregion
}
