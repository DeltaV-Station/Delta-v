using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.MedicalScanner;
using Robust.Shared.Timing;

namespace Content.Shared._DV.MedicalRecords;

/// <summary>
/// Handles changing the triage status of a patient and claiming them with a health analyzer.
/// </summary>
public sealed partial class TriageScannerSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedIdCardSystem _idCard = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    [Dependency] private EntityQuery<AccessComponent> _accessQuery;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TriageScannerComponent, AfterAutoHandleStateEvent>(OnHandleState);
        Subs.BuiEvents<TriageScannerComponent>(HealthAnalyzerUiKey.Key,
            subs =>
        {
            subs.Event<HealthAnalyzerTriageStatusMessage>(OnStatusSelected);
            subs.Event<HealthAnalyzerTriageClaimMessage>(OnClaim);
        });
    }

    /// <summary>
    /// Sets the medical record that an analyzer is showing. This doesn't change the actual station record.
    /// </summary>
    public void SetRecord(Entity<TriageScannerComponent?> analyzer, MedicalRecord? record)
    {
        if (!Resolve(analyzer, ref analyzer.Comp))
            return;

        if (analyzer.Comp.Record == record)
            return;

        analyzer.Comp.Record = record;
        Dirty(analyzer);
        UpdateUi(analyzer);
    }

    private void OnHandleState(Entity<TriageScannerComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateUi(ent);
    }

    private void OnStatusSelected(Entity<TriageScannerComponent> ent, ref HealthAnalyzerTriageStatusMessage args)
    {
        if (!Enum.IsDefined(args.TriageStatus) || GetLatestRecord(ent) is not { } record)
            return;

        // none also gets rid of the claim
        ChangeRecord(ent,
            args.TriageStatus == TriageStatus.None
            ? new MedicalRecord()
            : record with { Status = args.TriageStatus, LastUpdated = _timing.CurTime });
    }

    private void OnClaim(Entity<TriageScannerComponent> ent, ref HealthAnalyzerTriageClaimMessage args)
    {
        if (GetLatestRecord(ent) is not { } record)
            return;

        if (!_idCard.TryFindIdCard(args.Actor, out var idCard)
            || string.IsNullOrEmpty(idCard.Comp.FullName)
            || !_accessQuery.TryComp(idCard, out var access)
            || !access.Tags.Contains(ent.Comp.ClaimAccess))
        {
            return;
        }

        // claiming your own patient unclaims them
        var claimed = record.ClaimedName != idCard.Comp.FullName;
        ChangeRecord(ent,
            record with
        {
            ClaimedName = claimed ? idCard.Comp.FullName : null,
            LastUpdated = claimed ? _timing.CurTime : null,
        });
    }

    /// <summary>
    /// Gets the record that a change should be applied to. The one on the analyzer can be outdated,
    /// so the server replaces it with the actual station record.
    /// </summary>
    private MedicalRecord? GetLatestRecord(Entity<TriageScannerComponent> ent)
    {
        var ev = new GetTriageRecordEvent(ent.Comp.Record);
        RaiseLocalEvent(ent, ref ev);
        return ev.Record;
    }

    private void ChangeRecord(Entity<TriageScannerComponent> ent, MedicalRecord record)
    {
        SetRecord(ent.AsNullable(), record);

        var ev = new TriageRecordChangedEvent(record);
        RaiseLocalEvent(ent, ref ev);
    }

    private void UpdateUi(EntityUid analyzer)
    {
        if (_ui.TryGetOpenUi(analyzer, HealthAnalyzerUiKey.Key, out var bui))
            bui.Update();
    }
}

/// <summary>
/// Raised on a health analyzer before it changes a medical record, to get the current version of that record.
/// </summary>
[ByRefEvent]
public record struct GetTriageRecordEvent(MedicalRecord? Record);

/// <summary>
/// Raised on a health analyzer when someone uses it to change a medical record.
/// </summary>
[ByRefEvent]
public readonly record struct TriageRecordChangedEvent(MedicalRecord Record);
