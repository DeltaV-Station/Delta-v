namespace Content.Shared.Shipyard;

[RegisterComponent]
public sealed partial class ShipTokenComponent : Component
{
    /// <summary>
    /// The amount of tokens it provides to a console.
    /// </summary>
    [DataField(required: true)]
    public int Tokens;
}
