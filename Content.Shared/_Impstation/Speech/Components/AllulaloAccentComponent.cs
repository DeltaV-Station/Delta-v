using Content.Shared._Impstation.Speech.EntitySystems;
using Content.Shared.Speech.Components;
using Robust.Shared.GameStates;

namespace Content.Shared._Impstation.Speech.Components;

/// <summary>
///     Scraw!!
/// </summary>
[RegisterComponent, NetworkedComponent]
[Access(typeof(AllulaloAccentSystem))]
public sealed partial class AllulaloAccentComponent : BaseAccentComponent;
