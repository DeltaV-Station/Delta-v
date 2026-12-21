using Content.Shared.Speech.Components;
using Content.Shared.Chat;

namespace Content.Shared.Speech.EntitySystems;

public sealed partial class UnblockableSpeechSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnCheck(Entity<UnblockableSpeechComponent> ent, ref CheckIgnoreSpeechBlockerEvent args)
    {
        args.IgnoreBlocker = ent.Comp.Active; // DeltaV
    }

    /// <summary>
    /// DeltaV - Sets whether the unblockable speech is active, e.g. when the speech wire is cut.
    /// </summary>
    public void SetActive(Entity<UnblockableSpeechComponent?> ent, bool active)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        ent.Comp.Active = active;
    }
}
