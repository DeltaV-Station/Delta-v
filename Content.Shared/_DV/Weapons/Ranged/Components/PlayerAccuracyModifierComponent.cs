using Robust.Shared.GameStates;

namespace Content.Shared._DV.Weapons.Ranged.Components;

/// <summary>
/// Alters the accuracy of attached entity's held or wielded guns via
/// <see cref="Shared.Weapons.Ranged.Events.GunRefreshModifiersEvent"/>.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class PlayerAccuracyModifierComponent : Component
{
    /// <summary>
    ///  Angle, in degrees, an entity's aim can be offset by.
    /// </summary>
    [DataField]
    public Angle MaxSpreadAngle = Angle.FromDegrees(180f);
}
