using Robust.Shared.GameStates;

namespace Content.Shared._DV.MedicalRecords;

/// <summary>
/// Added to health analyzers that have scanned someone with a medical record, so that triage can be predicted.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
[Access(typeof(TriageScannerSystem))]
public sealed partial class TriageScannerComponent : Component
{
    /// <summary>
    /// Medical record of the scanned patient, or null if they don't have one.
    /// </summary>
    [DataField, AutoNetworkedField]
    public MedicalRecord? Record;
}
