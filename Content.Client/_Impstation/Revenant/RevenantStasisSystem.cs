using Content.Shared.Examine;
using Content.Shared.Interaction.Events;

namespace Content.Client.Revenant;

public sealed partial class RevenantStasisSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnExamine(Entity<RevenantStasisComponent> entity, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("revenant-stasis-regenerating"));
    }

    [SubscribeLocalEvent]
    private void OnAttemptDirection(EntityUid uid, RevenantStasisComponent comp, ChangeDirectionAttemptEvent args)
    {
        args.Cancel();
    }
}
