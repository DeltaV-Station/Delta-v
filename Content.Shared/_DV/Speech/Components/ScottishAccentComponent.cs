using Content.Shared._DV.Speech.EntitySystems;
using Content.Shared.Speech.Components;
using Robust.Shared.GameStates;

namespace Content.Shared._DV.Speech.Components;

[RegisterComponent, NetworkedComponent]
[Access(typeof(ScottishAccentSystem))]
public sealed partial class ScottishAccentComponent : BaseAccentComponent;
