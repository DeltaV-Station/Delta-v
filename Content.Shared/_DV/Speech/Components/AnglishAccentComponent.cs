using Content.Shared._DV.Speech.EntitySystems;
using Content.Shared.Speech.Components;
using Robust.Shared.GameStates;

namespace Content.Shared._DV.Speech.Components;

/// <summary>
/// Anglish tung, the component replaces some words with French, Latin, and other etymologies with Germanic and Norse variations.
/// </summary>
[RegisterComponent, NetworkedComponent]
[Access(typeof(AnglishAccentSystem))]
public sealed partial class AnglishAccentComponent : BaseAccentComponent;
