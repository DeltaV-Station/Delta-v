using Content.Shared.Access;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.MedicalScanner;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._DV.MedicalRecords;

/// <summary>
/// Handles changing the triage status of a patient and claiming them with a health analyzer.
/// </summary>
public sealed partial class TriageScannerSystem : EntitySystem
{
    private static readonly ProtoId<AccessLevelPrototype> ClaimAccess = "Medical";

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedIdCardSystem _idCard = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    [Dependency] private EntityQuery<AccessComponent> _accessQuery = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TriageScannerComponent, AfterAutoHandleStateEvent>(OnHandleState);
        Subs.BuiEvents<TriageScannerComponent>(HealthAnalyzerUiKey.Key, subs =>
        {
            subs.Event<HealthAnalyzerTriageStatusMessage>(OnStatusSelected);
            subs.Event<HealthAnalyzerTriageClaimMessage>(OnClaim);
        });
    }

    /// <summary>
    /// Sets the medical record that an analyzer is showing. This doesn't change the actual station record.
    /// </summary>
    public void SetRecord(EntityUid analyzer, MedicalRecord? record)
    {
        var comp = EnsureComp<TriageScannerComponent>(analyzer);
        if (comp.Record == record)
            return;

        comp.Record = record;
        Dirty(analyzer, comp);
        UpdateUi(analyzer);
    }

    private void OnHandleState(Entity<TriageScannerComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateUi(ent);
    }

    private void OnStatusSelected(Entity<TriageScannerComponent> ent, ref HealthAnalyzerTriageStatusMessage args)
    {
        if (ent.Comp.Record is not { } record || !Enum.IsDefined(args.TriageStatus))
            return;

        // none also gets rid of the claim
        ChangeRecord(ent, args.TriageStatus == TriageStatus.None
            ? new MedicalRecord()
            : record with { Status = args.TriageStatus, LastUpdated = _timing.CurTime });
    }

    private void OnClaim(Entity<TriageScannerComponent> ent, ref HealthAnalyzerTriageClaimMessage args)
    {
        if (ent.Comp.Record is not { } record)
            return;

        if (!_idCard.TryFindIdCard(args.Actor, out var idCard)
            || string.IsNullOrEmpty(idCard.Comp.FullName)
            || !_accessQuery.TryComp(idCard, out var access)
            || !access.Tags.Contains(ClaimAccess))
        {
            return;
        }

        // claiming your own patient unclaims them
        var claimed = record.ClaimedName != idCard.Comp.FullName;
        ChangeRecord(ent, record with
        {
            ClaimedName = claimed ? idCard.Comp.FullName : null,
            LastUpdated = claimed ? _timing.CurTime : null,
        });
    }

    private void ChangeRecord(Entity<TriageScannerComponent> ent, MedicalRecord record)
    {
        SetRecord(ent, record);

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
/// Raised on a health analyzer when someone uses it to change a medical record.
/// </summary>
[ByRefEvent]
public readonly record struct TriageRecordChangedEvent(MedicalRecord Record);
