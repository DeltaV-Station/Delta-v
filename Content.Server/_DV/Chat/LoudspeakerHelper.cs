using Content.Shared._Goobstation.Loudspeaker.Events;

namespace Content.Server._DV.Chat;

// Original code from goob, moved to a helper class and slightly tweaked to avoid code duplication.
public static class LoudspeakerHelper
{
    public static int? GetLoudspeakerFontSize(EntityUid messageSource, IEntityManager entityManager, bool isRadio = false, bool isChat = false)
    {
        int? loudSpeakFont = null;

        var getLoudspeakerEv = new GetLoudspeakerEvent();
        entityManager.EventBus.RaiseLocalEvent(messageSource, ref getLoudspeakerEv);

        if (getLoudspeakerEv.Loudspeakers != null)
            foreach (var loudspeaker in getLoudspeakerEv.Loudspeakers)
            {
                var loudSpeakerEv = new GetLoudspeakerDataEvent();
                entityManager.EventBus.RaiseLocalEvent(loudspeaker, ref loudSpeakerEv);

                if (loudSpeakerEv.IsActive && (isRadio && loudSpeakerEv.AffectRadio || isChat && loudSpeakerEv.AffectChat))
                {
                    loudSpeakFont = loudSpeakerEv.FontSize;
                    break;
                }
            }

        return loudSpeakFont;
    }
}
