using Content.Server.Medical.Components;
using Content.Shared._DV.MedicalRecords;

namespace Content.Server.Medical;

public sealed partial class HealthAnalyzerSystem
{
    [Dependency] private TriageScannerSystem _triageScanner = default!;

    private void InitializeTriage()
    {
        SubscribeLocalEvent<HealthAnalyzerComponent, GetTriageRecordEvent>(OnGetTriageRecord);
        SubscribeLocalEvent<HealthAnalyzerComponent, TriageRecordChangedEvent>(OnTriageRecordChanged);
    }

    private void OnGetTriageRecord(Entity<HealthAnalyzerComponent> ent, ref GetTriageRecordEvent args)
    {
        args.Record = GetScannedRecord(ent);
    }

    private void OnTriageRecordChanged(Entity<HealthAnalyzerComponent> ent, ref TriageRecordChangedEvent args)
    {
        if (ent.Comp.StationRecordKey is not { } key)
            return;

        _medicalRecords.SetStatus(key, args.Record);

        // someone else could be scanning the same person, dont make them wait for the next update
        var query = EntityQueryEnumerator<HealthAnalyzerComponent, TriageScannerComponent>();
        while (query.MoveNext(out var uid, out var analyzer, out var scanner))
        {
            if (analyzer.StationRecordKey is { } other && other.Equals(key))
                _triageScanner.SetRecord((uid, scanner), args.Record);
        }
    }

    /// <summary>
    /// Updates the medical record shown on an analyzer, for when it was changed by something else.
    /// </summary>
    private void UpdateTriage(Entity<HealthAnalyzerComponent?> analyzer)
    {
        if (!Resolve(analyzer, ref analyzer.Comp))
            return;

        var scanner = EnsureComp<TriageScannerComponent>(analyzer);
        _triageScanner.SetRecord((analyzer, scanner), GetScannedRecord((analyzer, analyzer.Comp)));
    }

    /// <summary>
    /// Gets the station record of whoever was scanned, or null if they don't have one.
    /// </summary>
    private MedicalRecord? GetScannedRecord(Entity<HealthAnalyzerComponent> analyzer)
    {
        // go by the key and not the patient, they could have swapped ids since the scan
        return analyzer.Comp.StationRecordKey is { } key
            ? _medicalRecords.GetMedicalRecord(key)
            : null;
    }
}
