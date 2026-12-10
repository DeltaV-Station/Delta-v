namespace Content.Shared.Shipyard;

[RegisterComponent]
public sealed partial class ShipTokenComponent : Component
{
    [DataField(required: true)]
    public int Tokens;
}
