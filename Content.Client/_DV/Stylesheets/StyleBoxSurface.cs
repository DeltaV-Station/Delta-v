using Robust.Client.Graphics;
using Robust.Shared.Prototypes;

namespace Content.Client._DV.Stylesheets;

/// <summary>
/// A moulded piece of plastic or metal, for the parts of a device that aren't a screen.
/// </summary>
public sealed class StyleBoxSurface : StyleBox
{
    private static readonly ProtoId<ShaderPrototype> Shader = "DVDeviceSurface";

    private ShaderInstance? _shader;

    /// <summary>
    /// Color of the material.
    /// </summary>
    public Color Color { get; init; }

    /// <summary>
    /// Color of the light behind the surface.
    /// </summary>
    public Color GlowColor { get; init; }

    /// <summary>
    /// Strength of the light behind the surface.
    /// </summary>
    public float Glow { get; init; }

    /// <summary>
    /// Radius of the corners, in virtual pixels.
    /// </summary>
    public float CornerRadius { get; init; } = 6f;

    /// <summary>
    /// How wide the sloped edge is, in virtual pixels.
    /// </summary>
    public float Bevel { get; init; } = 3f;

    /// <summary>
    /// How much the surface sticks out. Negative if it's sunk in.
    /// </summary>
    public float Raised { get; init; } = 1f;

    protected override void DoDraw(DrawingHandleScreen handle, UIBox2 box, float uiScale)
    {
        // stylesheets exist before prototypes do, so this has to wait until we actually draw
        _shader ??= CreateShader();
        _shader.SetParameter("uiScale", uiScale);

        var oldShader = handle.GetShader();
        handle.UseShader(_shader);
        handle.DrawRect(box, Color.White);
        handle.UseShader(oldShader);
    }

    private ShaderInstance CreateShader()
    {
        var shader = IoCManager.Resolve<IPrototypeManager>().Index(Shader).InstanceUnique();
        shader.SetParameter("surfaceColor", Color);
        shader.SetParameter("glowColor", GlowColor);
        shader.SetParameter("glow", Glow);
        shader.SetParameter("cornerRadius", CornerRadius);
        shader.SetParameter("bevel", Bevel);
        shader.SetParameter("raised", Raised);
        return shader;
    }
}
