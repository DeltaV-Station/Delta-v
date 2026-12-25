using Content.Client.Stylesheets.Palette;

namespace Content.Client._DV.Stylesheets.Palettes;

/// <summary>
/// The full set of colors a diegetic device interface is allowed to use, named by role.
/// Every device window uses exactly one of these.
/// </summary>
/// <param name="Background">The body of the device.</param>
/// <param name="OutOfFocus">Recessed surfaces, like the glass of a screen.</param>
/// <param name="Focus">Panels, tiles and keys the player is meant to look at.</param>
/// <param name="SecondaryText">Units, captions and other supporting text.</param>
/// <param name="PrimaryText">Regular text.</param>
/// <param name="Accent">Measured data that can change over time.</param>
/// <param name="Correct">Nominal states.</param>
/// <param name="Warning">Warnings and the current selection. A warning always needs an icon or a label next to it.</param>
/// <param name="Error">Critical states.</param>
public sealed record DevicePalette(
    Color Background,
    Color OutOfFocus,
    Color Focus,
    Color SecondaryText,
    Color PrimaryText,
    Color Accent,
    Color Correct,
    Color Warning,
    Color Error)
{
    // common sheetlets want full ColorPalettes so just make them out of the colors above
    public readonly ColorPalette Primary = Derive(Focus, Background, PrimaryText);
    public readonly ColorPalette Secondary = Derive(Focus, OutOfFocus, SecondaryText);
    public readonly ColorPalette Positive = Derive(Correct);
    public readonly ColorPalette Negative = Derive(Error);
    public readonly ColorPalette Highlight = Derive(Warning);

    private static ColorPalette Derive(Color color, Color? background = null, Color? text = null)
    {
        return ColorPalette.FromHexBase(color.ToHex(), element: color, background: background, text: text);
    }
}
