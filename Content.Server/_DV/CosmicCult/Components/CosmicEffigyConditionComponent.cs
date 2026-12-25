using Content.Shared.Whitelist;

namespace Content.Server.Objectives.Components;

[RegisterComponent]
public sealed partial class CosmicEffigyConditionComponent : Component
{
    [DataField]
    public EntityUid? EffigyTarget;

    /// <summary>
    /// Which warp points are in the list of valid effigy targets
    /// </summary>
    [DataField]
    public EntityWhitelist? Whitelist;

    /// <summary>
    /// Which warp points are excluded from the list of valid effigy targets
    /// </summary>
    [DataField]
    public EntityWhitelist? Blacklist;
}
