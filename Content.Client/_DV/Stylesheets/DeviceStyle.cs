using Content.Client.Stylesheets;
using Robust.Client.UserInterface;

namespace Content.Client._DV.Stylesheets;

/// <summary>
/// Style classes and properties shared by the diegetic device controls.
/// </summary>
public static class DeviceStyle
{
    /// The frame that a screen is set into.
    public const string Bezel = "DeviceBezel";
    /// A filled bar on a screen. Text on it has to be inverted.
    public const string Bar = "DeviceBar";
    /// An outlined section of a screen.
    public const string Tile = "DeviceTile";
    /// A physical button on the body of a device.
    public const string Key = "DeviceKey";
    /// A small indicator light. Combine with a severity.
    public const string Lamp = "DeviceLamp";
    /// Regular text on a screen.
    public const string Text = "DeviceText";
    /// Dark text, for putting on top of something bright.
    public const string Inverted = "DeviceInverted";
    /// A symbol that isn't in the device font, for putting on top of something bright.
    public const string Icon = "DeviceIcon";
    /// Text that should be readable from across the room.
    public const string Display = "DeviceDisplay";
    /// The manufacturer's logo on a screen.
    public const string Logo = "DeviceLogo";
    /// A faint version of the logo, for filling empty space.
    public const string Watermark = "DeviceWatermark";
    /// Small print, like units and captions.
    public const string Caption = "DeviceCaption";
    /// The name of a readout or a section.
    public const string Heading = "DeviceHeading";
    /// A value shown as text instead of on a segment display.
    public const string Value = "DeviceValue";

    /// Color of lit up parts of a readout.
    public const string PropertyReadoutOn = "readout-on";
    /// Color of parts of a readout that aren't lit up.
    public const string PropertyReadoutOff = "readout-off";
    /// Color of the glass that a screen is made of.
    public const string PropertyGlass = "glass";

    /// <summary>
    /// Restyles a control to match a severity, replacing the previous one.
    /// </summary>
    public static void SetSeverity(this Control control, DeviceSeverity severity)
    {
        control.RemoveStyleClass(StyleClass.Positive);
        control.RemoveStyleClass(StyleClass.Highlight);
        control.RemoveStyleClass(StyleClass.Negative);

        switch (severity)
        {
            case DeviceSeverity.Nominal:
                control.AddStyleClass(StyleClass.Positive);
                break;
            case DeviceSeverity.Warning:
                control.AddStyleClass(StyleClass.Highlight);
                break;
            case DeviceSeverity.Critical:
                control.AddStyleClass(StyleClass.Negative);
                break;
        }
    }
}

/// <summary>
/// The distinct danger levels a device interface can show.
/// </summary>
public enum DeviceSeverity : byte
{
    /// <summary>
    /// Plain data that isn't good or bad.
    /// </summary>
    None,
    Nominal,
    Warning,
    Critical,
}
