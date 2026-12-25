using System.Linq;
using Content.Client._DV.Stylesheets.Palettes;
using Content.Client._DV.Stylesheets.Sheetlets;
using Content.Client.Stylesheets;
using Content.Client.Stylesheets.Fonts;
using Content.Client.Stylesheets.Palette;
using Content.Client.Stylesheets.SheetletConfigs;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Robust.Client.UserInterface.StylesheetHelpers;

namespace Content.Client._DV.Stylesheets.Stylesheets;

/// <summary>
/// Base stylesheet for diegetic device interfaces. All of them share the same building blocks,
/// and only differ in the <see cref="DevicePalette"/> they use.
/// </summary>
/// <remarks>
/// To use one, set the Stylesheet property of a FancyWindow to its name.
/// </remarks>
public abstract class DeviceStylesheet : CommonStylesheet, IButtonConfig
{
    private const int PrimaryFontSize = 12;
    private const int FontSizeStep = 2;

    // collection expression here = sandbox error, SystemStylesheet has the same thing
    // ReSharper disable once UseCollectionExpression
    private readonly List<(string?, int)> _commonFontSizes = new()
    {
        (null, PrimaryFontSize),
        (StyleClass.FontSmall, PrimaryFontSize - FontSizeStep),
        (StyleClass.FontLarge, PrimaryFontSize + FontSizeStep),
    };

    public sealed override NotoFontFamilyStack BaseFont { get; }

    /// <summary>
    /// The one palette used by every control under this stylesheet.
    /// </summary>
    public abstract DevicePalette Palette { get; }

    public override ColorPalette PrimaryPalette => Palette.Primary;
    public override ColorPalette SecondaryPalette => Palette.Secondary;
    public override ColorPalette PositivePalette => Palette.Positive;
    public override ColorPalette NegativePalette => Palette.Negative;
    public override ColorPalette HighlightPalette => Palette.Highlight;

    // warning color is also the selection color
    ColorPalette IButtonConfig.ButtonPalette => PrimaryPalette with { PressedElement = Palette.Warning };

    public override Dictionary<Type, ResPath[]> Roots => new()
    {
        { typeof(TextureResource), [] },
    };

    protected DeviceStylesheet(object config, StylesheetManager man) : base(config)
    {
        BaseFont = new NotoFontFamilyStack(ResCache);
        var rules = new[]
        {
            GetRulesForFont(null, BaseFont, _commonFontSizes),
            [
                Element().Prop(Label.StylePropertyFont, BaseFont.GetFont(PrimaryFontSize)),
            ],
            GetAllSheetletRules<PalettedStylesheet, CommonSheetletAttribute>(man),
            GetAllSheetletRules<DeviceStylesheet, CommonSheetletAttribute>(man),
            // has to go last or the common sheetlets override it
            GetSheetletRules<DeviceStylesheet>(typeof(DeviceSheetlet), man),
        };

        Stylesheet = new Stylesheet(rules.SelectMany(x => x).ToArray());
    }
}
