using Content.Client._DV.Stylesheets.Stylesheets;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Client.Stylesheets.Stylesheets;
using Content.Client.UserInterface.Controls;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Utility;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client._DV.Stylesheets.Sheetlets;

/// <summary>
/// The look of the shared device building blocks.
/// </summary>
/// <remarks>
/// This isn't a common sheetlet because it has to be loaded after all of them, see <see cref="DeviceStylesheet"/>.
/// </remarks>
public sealed class DeviceSheetlet : Sheetlet<DeviceStylesheet>
{
    private const string MonoFont = "/Fonts/RobotoMono/RobotoMono-Regular.ttf";
    private const string MonoFontBold = "/Fonts/RobotoMono/RobotoMono-Bold.ttf";

    private static readonly ResPath LogoPath = new("ntlogo.svg.png");
    private const string LargeLogo = "/Textures/_DV/Interface/ntlogo_large.png";

    public override StyleRule[] GetRules(DeviceStylesheet sheet, object config)
    {
        var palette = sheet.Palette;

        var body = new StyleBoxSurface { Color = palette.Focus, CornerRadius = 16f, Bevel = 6f };
        var bezel = new StyleBoxSurface { Color = palette.Background, CornerRadius = 18f, Bevel = 5f, Raised = -1f };
        bezel.SetContentMarginOverride(StyleBox.Margin.All, 5);

        var tile = new StyleBoxFlat(palette.Accent.WithAlpha(0.015f))
        {
            BorderColor = palette.Accent.WithAlpha(0.2f),
            BorderThickness = new Thickness(1),
        };
        tile.SetContentMarginOverride(StyleBox.Margin.Horizontal, 6);
        tile.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);

        var bar = new StyleBoxFlat(palette.Accent);
        bar.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        bar.SetContentMarginOverride(StyleBox.Margin.Vertical, 1);

        var largeLogo = ResCache.GetTexture(LargeLogo);

        var rules = new List<StyleRule>
        {
            // window
            E<PanelContainer>().Class(StyleClass.BackgroundPanel).Panel(body).Modulate(Color.White),
            E<PanelContainer>().Class(StyleClass.LowDivider).Panel(new StyleBoxFlat(palette.Background)),
            E<Label>()
                .Class("FancyWindowTitle")
                .Font(ResCache.GetFont(MonoFont, 11))
                .FontColor(palette.SecondaryText)
                .Margin(new Thickness(12, 4)),
            E<TextureRect>()
                .Class("NTLogoDark")
                .Prop(TextureRect.StylePropertyTexture, sheet.GetTextureOr(LogoPath, NanotrasenStylesheet.TextureRoot))
                .Modulate(palette.SecondaryText),
            WindowButton(DefaultWindow.StyleClassWindowCloseButton).PseudoNormal().Modulate(palette.PrimaryText),
            WindowButton(DefaultWindow.StyleClassWindowCloseButton).PseudoHovered().Modulate(palette.Error),
            WindowButton(DefaultWindow.StyleClassWindowCloseButton).PseudoPressed().Modulate(palette.Warning),
            WindowButton(FancyWindow.StyleClassWindowHelpButton).PseudoNormal().Modulate(palette.PrimaryText),
            WindowButton(FancyWindow.StyleClassWindowHelpButton).PseudoHovered().Modulate(palette.Accent),
            WindowButton(FancyWindow.StyleClassWindowHelpButton).PseudoPressed().Modulate(palette.Warning),

            // regular text
            E<Label>().FontColor(palette.PrimaryText),
            E<RichTextLabel>().Modulate(palette.PrimaryText),
            E<Label>().Class(StyleClass.LabelSubText).FontColor(palette.SecondaryText),
            E<Label>().Class(StyleClass.LabelWeak).FontColor(palette.SecondaryText),

            // screen text
            E().Class(DeviceStyle.Text).Font(ResCache.GetFont(MonoFont, 14)),
            E<Label>().Class(DeviceStyle.Caption).Font(ResCache.GetFont(MonoFont, 12)).FontColor(palette.SecondaryText),
            E<Label>().Class(DeviceStyle.Heading).Font(ResCache.GetFont(MonoFont, 14)).FontColor(palette.SecondaryText),
            E<Label>().Class(DeviceStyle.Value).Font(ResCache.GetFont(MonoFontBold, 15)).FontColor(palette.Accent),
            E<Label>().Class(DeviceStyle.Display).Font(ResCache.GetFont(MonoFontBold, 26)).FontColor(palette.Accent),
            E<Label>().Class(DeviceStyle.Icon).Font(sheet.BaseFont.GetFont(14)).FontColor(palette.Background),
            // for text on bright bars
            E<Label>().Class(DeviceStyle.Inverted).Font(ResCache.GetFont(MonoFontBold, 16)).FontColor(palette.Background),
            E<RichTextLabel>().Class(DeviceStyle.Inverted).Font(ResCache.GetFont(MonoFontBold, 13)).Modulate(palette.Background),

            // logos
            E<TextureRect>().Class(DeviceStyle.Logo).Prop(TextureRect.StylePropertyTexture, largeLogo).Modulate(palette.Accent),
            E<TextureRect>().Class(DeviceStyle.Watermark).Prop(TextureRect.StylePropertyTexture, largeLogo).Modulate(palette.Accent.WithAlpha(0.06f)),

            // panels
            E<PanelContainer>().Class(DeviceStyle.Bezel).Panel(bezel),
            E<PanelContainer>().Class(DeviceStyle.Tile).Panel(tile),
            E<PanelContainer>().Class(DeviceStyle.Bar).Panel(bar),
            E<PanelContainer>().Class(DeviceStyle.Lamp).Panel(new StyleBoxFlat(palette.SecondaryText)),

            // readouts
            E()
                .Prop(DeviceStyle.PropertyReadoutOn, palette.Accent)
                .Prop(DeviceStyle.PropertyReadoutOff, palette.Accent.WithAlpha(0.035f))
                .Prop(DeviceStyle.PropertyGlass, palette.OutOfFocus),

            // keys
            Key().PseudoNormal().Box(KeyBox(palette.Focus, palette.Accent, 0.05f)).Modulate(Color.White),
            Key().PseudoHovered().Box(KeyBox(palette.Focus, palette.Accent, 0.3f)).Modulate(Color.White),
            Key().PseudoPressed().Box(KeyBox(palette.Warning, palette.Warning, 0.5f, -0.5f)).Modulate(Color.White),
            Key().PseudoDisabled().Box(KeyBox(palette.Background, palette.Accent, 0f)).Modulate(Color.White),
            Key().ParentOf(E<Label>()).Font(ResCache.GetFont(MonoFontBold, 12)),

            // selected buttons are bright orange, white text on that is unreadable
            CButton().PseudoPressed().ParentOf(E<Label>()).FontColor(palette.Background),
            CButton().PseudoDisabled().ParentOf(E<Label>()).FontColor(palette.SecondaryText),
        };

        AddSeverityRules(rules, bar, StyleClass.Positive, palette.Correct);
        AddSeverityRules(rules, bar, StyleClass.Highlight, palette.Warning);
        AddSeverityRules(rules, bar, StyleClass.Negative, palette.Error);

        return rules.ToArray();
    }

    /// <summary>
    /// Adds the variants of the building blocks that are used to show a severity.
    /// </summary>
    private static void AddSeverityRules(List<StyleRule> rules, StyleBoxFlat bar, string severity, Color color)
    {
        rules.AddRange([
            E<Label>().Class(DeviceStyle.Caption).Class(severity).FontColor(color),
            E<Label>().Class(DeviceStyle.Heading).Class(severity).FontColor(color),
            E<Label>().Class(DeviceStyle.Value).Class(severity).FontColor(color),
            E<Label>().Class(DeviceStyle.Display).Class(severity).FontColor(color),
            E<PanelContainer>().Class(DeviceStyle.Bar).Class(severity).Panel(new StyleBoxFlat(bar) { BackgroundColor = color }),
            E<PanelContainer>().Class(DeviceStyle.Lamp).Class(severity).Panel(new StyleBoxFlat(color)),
            E().Class(severity).Prop(DeviceStyle.PropertyReadoutOn, color).Prop(DeviceStyle.PropertyReadoutOff, color.WithAlpha(0.035f)),
        ]);
    }

    private static StyleBoxSurface KeyBox(Color color, Color glowColor, float glow, float raised = 1f)
    {
        var box = new StyleBoxSurface
        {
            Color = color,
            GlowColor = glowColor,
            Glow = glow,
            Raised = raised,
            CornerRadius = 5f,
            Bevel = 4f,
        };
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, 5);
        return box;
    }

    private static MutableSelectorElement CButton()
    {
        return E<ContainerButton>().Class(ContainerButton.StyleClassButton);
    }

    private static MutableSelectorElement WindowButton(string styleClass)
    {
        return E<TextureButton>().Class(styleClass);
    }

    private static MutableSelectorElement Key()
    {
        return CButton().Class(DeviceStyle.Key);
    }
}
