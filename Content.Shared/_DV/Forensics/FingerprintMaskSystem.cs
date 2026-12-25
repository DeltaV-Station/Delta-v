using Content.Shared.Forensics;
using Content.Shared.Forensics.Components;
using Content.Shared.Inventory;

namespace Content.Shared._DV.Forensics;

public sealed partial class FingerprintMaskSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnTryAccessFingerprint(Entity<FingerprintMaskComponent> ent, ref InventoryRelayedEvent<TryAccessFingerprintEvent> args)
    {
        if (args.Args.Cancelled)
            return;

        args.Args.Blocker = ent;
        args.Args.Cancel();
    }
}
