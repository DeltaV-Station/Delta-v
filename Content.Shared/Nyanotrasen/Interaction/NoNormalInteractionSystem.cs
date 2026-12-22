using Content.Shared.Interaction.Events;

namespace Content.Shared.Nyanotrasen.Interaction
{
    public sealed partial class NoNormalInteractionSystem : EntitySystem
    {

        [SubscribeLocalEvent]
        private void OnInteractionAttempt(EntityUid uid, NoNormalInteractionComponent component, InteractionAttemptEvent args)
        {
            args.Cancelled = true;
        }
    }
}
