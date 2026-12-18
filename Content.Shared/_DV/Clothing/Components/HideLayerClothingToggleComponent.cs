using Robust.Shared.GameStates;

namespace Content.Shared._DV.Clothing.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HideLayerClothingToggleComponent : Component
{
    /// <summary>
    /// True if the <see cref="HideLayerClothingComponent"/> should hide layers
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Active = true;
}
