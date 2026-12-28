using Content.Shared._Impstation.Speech.EntitySystems;
using Content.Shared.Speech.Components;
using Robust.Shared.GameStates;

namespace Content.Shared._Impstation.Speech.Components;

/// <summary>
///     Removes contractions (e.g. "can't," "don't," etc.)
/// </summary>
[RegisterComponent, NetworkedComponent]
[Access(typeof(NoContractionsAccentSystem))]
public sealed partial class NoContractionsAccentComponent : BaseAccentComponent;
