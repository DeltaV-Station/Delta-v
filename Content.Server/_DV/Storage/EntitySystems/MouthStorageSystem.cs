using Content.Shared._DV.Storage.Components;
using Content.Shared._DV.Storage.EntitySystems;
using Content.Shared.Speech;
using Content.Shared.Speech.EntitySystems;
using Content.Shared.Storage;

namespace Content.Server._DV.Storage.EntitySystems;

public sealed partial class MouthStorageSystem : SharedMouthStorageSystem
{
    [Dependency] private ReplacementAccentSystem _replacement = default!;

    // Force you to mumble if you have items in your mouth
    [SubscribeLocalEvent]
    private void OnAccent(Entity<MouthStorageComponent> ent, ref AccentGetEvent args)
    {
        if (IsMouthBlocked(ent.Comp))
            args.Message = _replacement.ApplyReplacements(args.Message, "mumble");
    }
}
