using Content.Shared._DV.MedicalRecords;
using Content.Shared.Access.Systems;
using Content.Shared.StationRecords;
using Content.Server.StationRecords.Systems;
using Robust.Shared.Timing;

namespace Content.Server._DV.MedicalRecords;

public sealed partial class MedicalRecordsSystem : SharedMedicalRecordsSystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private AccessReaderSystem _access = default!;
    private static readonly TimeSpan ExpirationTime = TimeSpan.FromMinutes(5);

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<AfterGeneralRecordCreatedEvent>(OnGeneralRecordCreated);
    }

    private void OnGeneralRecordCreated(AfterGeneralRecordCreatedEvent evt)
    {
        _records.AddRecordEntry(evt.Key, new MedicalRecord());
        _records.Synchronize(evt.Key);
    }

    public void SetStatus(StationRecordKey key, MedicalRecord record)
    {
        var name = _records.RecordName(key);
        if (!string.IsNullOrEmpty(name))
            UpdateMedicalRecords(name, record);

        _records.AddRecordEntry(key, record);
        _records.Synchronize(key);
    }

    /// <summary>
    /// Gets a medical record by its key, resetting it first if it has expired.
    /// </summary>
    public MedicalRecord? GetMedicalRecord(StationRecordKey key)
    {
        if (!_records.TryGetRecord<MedicalRecord>(key, out var record))
            return null;

        if (record.LastUpdated != null && (_timing.CurTime - record.LastUpdated.Value) >= ExpirationTime)
        {
            record = record with { Status = TriageStatus.None, ClaimedName = null, LastUpdated = null };
            SetStatus(key, record);
        }

        return record;
    }

    public MedicalRecord? GetMedicalRecords(EntityUid patient)
    {
        _access.FindStationRecordKeys(patient, out var keys);
        foreach (var key in keys)
        {
            if (GetMedicalRecord(key) is { } record)
                return record;
        }
        foreach (var key in keys)
        {
            var medicalRecord = new MedicalRecord();
            SetStatus(key, medicalRecord);
            return medicalRecord;
        }
        return null;
    }

    public StationRecordKey? GetMedicalRecordsKey(EntityUid patient)
    {
        _access.FindStationRecordKeys(patient, out var keys);
        foreach (var key in keys)
        {
            if (_records.TryGetRecord<MedicalRecord>(key, out var record))
                return key;
        }
        foreach (var key in keys)
        {
            SetStatus(key, new MedicalRecord());
            return key;
        }
        return null;
    }
}
