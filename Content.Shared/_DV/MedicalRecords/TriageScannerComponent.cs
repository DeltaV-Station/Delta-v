using Content.Shared.Access;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DV.MedicalRecords;

/// <summary>
/// Lets a health analyzer triage and claim whoever it scanned. Added automatically by the first scan,
/// so it only has to be on the prototype if the defaults need to be changed.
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

    /// <summary>
    /// Access that the user's ID card needs to claim a patient.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ProtoId<AccessLevelPrototype> ClaimAccess = "Medical";
}
