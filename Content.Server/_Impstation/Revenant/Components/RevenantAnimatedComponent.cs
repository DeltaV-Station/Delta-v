using System.Threading;
using Content.Server._Impstation.Revenant.EntitySystems;
using Content.Shared.Revenant.Components;
using Robust.Shared.GameStates;
using Robust.Shared.Physics;

namespace Content.Server._Impstation.Revenant.Components;

[RegisterComponent, NetworkedComponent]
[Access(typeof(RevenantAnimatedSystem))]
[AutoGenerateComponentPause]
public sealed partial class RevenantAnimatedComponent : Component
{
    /// <summary>
    /// The revenant that animated this item. Used for initialization.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly)]
    public Entity<RevenantComponent>? Revenant;

    /// <summary>
    /// Components added to make this item animated.
    /// Removed when the item becomes inanimate.
    /// </summary>
    public List<Component> AddedComponents = new();

    /// <summary>
    /// The kind of physics type it was before being animated.
    /// </summary>
    public BodyType PreviousBodyType;

    /// <summary>
    /// When the item should become inanimate. If null,
    /// the item never becomes inanimate.
    /// </summary>
    [AutoPausedField]
    public TimeSpan? EndTime;
}
