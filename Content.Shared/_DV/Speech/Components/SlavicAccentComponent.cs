using Content.Shared._DV.Speech.EntitySystems;
using Content.Shared.Speech.Components;
using Robust.Shared.GameStates;

namespace Content.Shared._DV.Speech.Components;

[RegisterComponent, NetworkedComponent]
[Access(typeof(SlavicAccentSystem))]
public sealed partial class SlavicAccentComponent : BaseAccentComponent
{
    /// <summary>
    /// The chance (0.0 to 1.0) that articles like "the", "a", "an" will be removed from sentences, default is 80%.
    /// </summary>
    [DataField]
    public float ArticleRemovalChance = 0.8f;

    /// <summary>
    /// The chance (0.0 to 1.0) that "tovarisch" will be replaced with "komrade" (comrade) instead, default is 20%.
    /// </summary>
    [DataField]
    public float KomradeReplacementChance = 0.2f;
}
