using Content.Shared.Radio;
using Content.Shared._DV.Shipyard.Prototypes;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DV.Shipyard;

/// <summary>
/// Component for the shipyard console.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ShipyardConsoleComponent : Component
{
    /// <summary>
    /// Sound played when the ship can't be bought for any reason.
    /// </summary>
    [DataField]
    public SoundSpecifier DenySound = new SoundPathSpecifier("/Audio/Effects/Cargo/buzz_sigh.ogg");

    /// <summary>
    /// Sound played when a ship is purchased.
    /// </summary>
    [DataField]
    public SoundSpecifier ConfirmSound = new SoundPathSpecifier("/Audio/Effects/Cargo/ping.ogg");

    /// <summary>
    /// Radio channel to send the purchase announcement to.
    /// </summary>
    [DataField]
    public ProtoId<RadioChannelPrototype> Channel = "Command";

    /// <summary>
    /// If false, shuttles won't use the station's bank or tokens and will be available at no cost.
    /// </summary>
    [DataField]
    public bool IsFree = false;

    /// <summary>
    /// The list of selectable categories. Note that this does not filter ships, just allows some categories to be hidden from crew (e.g. CentComm, ERT). Does not need to include All.
    /// </summary>
    [DataField(required: true)]
    public List<ProtoId<VesselCategoryPrototype>> Categories = new();

    /// <summary>
    /// If not null, will attempt to set the category when opening the shipyard console.
    /// </summary>
    [DataField]
    public ProtoId<VesselCategoryPrototype>? DefaultCategory = null;

    /// <summary>
    /// If true, shuttles won't use money and will use tokens instead.
    /// </summary>
    [DataField]
    public bool UseTokens = false;

    /// <summary>
    /// The number of tokens in the console.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Tokens = 0;

    /// <summary>
    /// If true, you can only use it to buy one shuttle.
    /// </summary>
    [DataField]
    public bool SingleUse = false;

    /// <summary>
    /// Stores if the console has been used or not.
    /// </summary>
    [DataField]
    public bool Used = false;

    /// <summary>
    /// Stores what tokens the console uses.
    /// </summary>
    [DataField]
    public EntityWhitelist? TokenWhitelist;

    /// <summary>
    /// Stores if war has been declared.
    /// </summary>
    [DataField]
    public bool WarDeclared = false;
}
