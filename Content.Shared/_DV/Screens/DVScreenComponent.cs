using Content.Shared.AlertLevel;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DV.Screens;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), AutoGenerateComponentPause]
[Access(typeof(DVSharedScreenSystem))]
public sealed partial class DVScreenComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<AlertLevelPrototype>? AlertLevel;

    [DataField, AutoNetworkedField]
    public bool ShowAlertBorder;

    [DataField, AutoNetworkedField]
    public DVScreenContent Content = DVScreenContent.Text;

    #region Text Screens

    [DataField, AutoNetworkedField]
    public string Line1 = string.Empty;

    [DataField, AutoNetworkedField]
    public string Line2 = string.Empty;

    #endregion

    #region ETA Screens

    [DataField, AutoNetworkedField]
    public bool ScreenIsAtDestination;

    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan TargetTime = TimeSpan.Zero;

    #endregion
}

[Serializable, NetSerializable]
public enum DVScreenVisuals : byte
{
    AlertLevel,
    ShowAlertBorder,
    Content,
}

[Serializable, NetSerializable]
public enum DVScreenContent : byte
{
    Text,
    CurrentTime,
    EstimatedTimeOfArrival,
    AlertLevel,
}
