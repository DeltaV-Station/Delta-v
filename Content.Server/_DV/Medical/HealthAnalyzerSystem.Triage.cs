using Content.Server.Medical.Components;
using Content.Shared._DV.MedicalRecords;

namespace Content.Server.Medical;

public sealed partial class HealthAnalyzerSystem
{
    [Dependency] private TriageScannerSystem _triageScanner = default!;

    private void InitializeTriage()
    {
        SubscribeLocalEvent<HealthAnalyzerComponent, TriageRecordChangedEvent>(OnTriageRecordChanged);
    }

    private void OnTriageRecordChanged(Entity<HealthAnalyzerComponent> ent, ref TriageRecordChangedEvent args)
    {
        if (ent.Comp.StationRecordKey is not { } key)
            return;

        _medicalRecords.SetStatus(key, args.Record);

        // someone else could be scanning the same person, dont make them wait for the next update
        var query = EntityQueryEnumerator<HealthAnalyzerComponent, TriageScannerComponent>();
        while (query.MoveNext(out var uid, out var analyzer, out _))
        {
            if (analyzer.StationRecordKey is { } other && other.Equals(key))
                _triageScanner.SetRecord(uid, args.Record);
        }
    }

    /// <summary>
    /// Updates the medical record shown on an analyzer, for when it was changed by something else.
    /// </summary>
    private void UpdateTriage(EntityUid analyzer, MedicalRecord? record)
    {
        // no key means nothing gets saved, so dont show the buttons at all
        if (!TryComp<HealthAnalyzerComponent>(analyzer, out var comp) || comp.StationRecordKey == null)
            record = null;

        _triageScanner.SetRecord(analyzer, record);
    }
}
