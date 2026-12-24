using Content.Client._DV.Stylesheets.Palettes;
using Content.Client.Stylesheets;

namespace Content.Client._DV.Stylesheets.Stylesheets;

/// <summary>
/// Device stylesheet for cutting-edge science and medical equipment.
/// </summary>
public sealed class HologlassStylesheet(object config, StylesheetManager man) : DeviceStylesheet(config, man)
{
    public override string StylesheetName => "Hologlass";

    public override DevicePalette Palette => DevicePalettes.Hologlass;
}
