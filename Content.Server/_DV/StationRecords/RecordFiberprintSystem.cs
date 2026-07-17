using Content.Server.Forensics;
using Content.Shared._DV.Forensics;

namespace Content.Server._DV.StationRecords;

/// <summary>
/// Uses fiberprints as the record fingerprint for mobs without fingerprints, like IPCs.
/// </summary>
public sealed class RecordFiberprintSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<FiberComponent, GetRecordFingerprintEvent>(OnGetRecordFingerprint);
    }

    private void OnGetRecordFingerprint(Entity<FiberComponent> ent, ref GetRecordFingerprintEvent args)
    {
        args.Fingerprint ??= ent.Comp.Fiberprint;
    }
}
