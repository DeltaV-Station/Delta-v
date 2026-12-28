using Content.Shared._DV.Speech.EntitySystems;
using Content.Shared._DV.Speech.Prototypes;
using Content.Shared.Speech.Components;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DV.Speech.Components;

[RegisterComponent, NetworkedComponent]
[Access(typeof(SyllableObfuscationAccentSystem))]
public sealed partial class SyllableObfuscationAccentComponent : BaseAccentComponent
{
    [DataField(required: true)]
    public ProtoId<SyllableObfuscationAccentPrototype> Accent;
}
