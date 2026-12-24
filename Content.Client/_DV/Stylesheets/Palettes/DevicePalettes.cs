namespace Content.Client._DV.Stylesheets.Palettes;

/// <summary>
/// Stores all the device palettes.
/// </summary>
public static class DevicePalettes
{
    /// <summary>
    /// Grey and blue, for modern science and medical equipment whose main job is showing a measured value.
    /// </summary>
    public static readonly DevicePalette Hologlass = new(
        Background: HologlassPalette.Background,
        OutOfFocus: HologlassPalette.OutOfFocus,
        Focus: HologlassPalette.PanelInFocus,
        SecondaryText: HologlassPalette.SecondaryText,
        PrimaryText: HologlassPalette.PrimaryText,
        Accent: HologlassPalette.PrimaryAccent,
        Correct: HologlassPalette.Correct,
        Warning: HologlassPalette.WarningSelection,
        Error: HologlassPalette.Error);
}
