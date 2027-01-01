using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Content.Client._DV.Stylesheets;
using Content.Shared._DV.CCVars;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Graphics;
using Robust.Shared.Prototypes;

namespace Content.Client._DV.UserInterface.Controls;

/// <summary>
/// Renders its children into a texture, and then draws that texture through a shader.
/// Can be nested. Colors for the shader come from the <see cref="DeviceStyle.PropertyReadoutOn"/> and
/// <see cref="DeviceStyle.PropertyGlass"/> style properties, everything else is set on the shader prototype.
/// </summary>
/// <remarks>
/// Tooltips and popups open outside of this, so the shader doesn't apply to them.
/// </remarks>
public sealed partial class ShaderContainer : Container
{
    private static readonly ProtoId<ShaderPrototype> BlurShader = "DVGlowBlur";

    /// How bright something has to be to glow, from 0 to 1.
    private const float GlowThreshold = 0.3f;
    /// The glow is blurry anyway, so it doesn't need the full resolution.
    private const int GlowDownscale = 2;

    [Dependency] private IClyde _clyde = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;

    private ShaderInstance? _shader;
    private readonly ShaderInstance _blurHorizontal;
    private readonly ShaderInstance _blurVertical;

    private IRenderTexture? _target;
    private IRenderTexture? _glowHorizontal;
    private IRenderTexture? _glow;
    private string? _shaderId;

    // lambdas that capture stuff allocate every frame, so these are made once and get their arguments from the fields below
    private readonly Action _drawChildren;
    private readonly Action _drawPass;
    private IRenderHandle? _renderHandle;
    private Texture? _passSource;
    private ShaderInstance? _passShader;
    private Vector2i _passSize;

    /// <summary>
    /// ID of the <see cref="ShaderPrototype"/> to use.
    /// </summary>
    [ViewVariables]
    public string? Shader
    {
        get => _shaderId;
        set
        {
            _shaderId = value;
            _shader = value == null ? null : _prototype.Index<ShaderPrototype>(value).InstanceUnique();
        }
    }

    /// <summary>
    /// Whether to give the shader a blurred version of the children, as a texture called glowMap.
    /// How visible it should be is in glowIntensity, which players can change with <see cref="DCCVars.DeviceGlow"/>.
    /// </summary>
    [ViewVariables]
    public bool Glow { get; set; }

    public ShaderContainer()
    {
        IoCManager.InjectDependencies(this);
        RectClipContent = true;

        _blurHorizontal = _prototype.Index(BlurShader).InstanceUnique();
        _blurVertical = _prototype.Index(BlurShader).InstanceUnique();

        _drawChildren = DrawChildren;
        _drawPass = DrawPass;
    }

    protected override void Draw(IRenderHandle renderHandle)
    {
        var size = PixelSize;
        if (size.X <= 0 || size.Y <= 0)
            return;

        EnsureTarget(ref _target, size);

        var handle = renderHandle.DrawingHandleScreen;
        var modulate = handle.Modulate;
        _renderHandle = renderHandle;

        // Color.Transparent is actually transparent WHITE, dont use it here
        renderHandle.RenderInRenderTarget(_target, _drawChildren, Color.Black.WithAlpha(0f));

        var glowIntensity = Glow ? Math.Clamp(_config.GetCVar(DCCVars.DeviceGlow), 0f, 1f) : 0f;
        // blurring isnt free so dont bother if its turned off
        if (glowIntensity > 0f)
            DrawGlow(renderHandle, _target.Texture, size);

        _renderHandle = null;
        handle.Modulate = modulate;
        UpdateParameters(size, glowIntensity);
        handle.UseShader(_shader);
        handle.DrawTextureRect(_target.Texture, UIBox2.FromDimensions(Vector2.Zero, size));
        handle.UseShader(null);
    }

    private void DrawChildren()
    {
        if (_renderHandle is not { } renderHandle)
            return;

        ResetHandle(renderHandle);
        foreach (var child in Children)
        {
            if (child.Visible)
                _ui.RenderControl(renderHandle, child, child.PixelPosition);
        }
    }

    private void DrawGlow(IRenderHandle renderHandle, Texture source, Vector2i size)
    {
        var glowSize = Vector2i.ComponentMax(size / GlowDownscale, Vector2i.One);
        EnsureTarget(ref _glowHorizontal, glowSize);
        EnsureTarget(ref _glow, glowSize);

        _blurHorizontal.SetParameter("direction", new Vector2(UIScale / glowSize.X, 0f));
        _blurHorizontal.SetParameter("threshold", GlowThreshold);
        _blurVertical.SetParameter("direction", new Vector2(0f, UIScale / glowSize.Y));
        _blurVertical.SetParameter("threshold", 0f);

        RunPass(renderHandle, source, _glowHorizontal, _blurHorizontal);
        RunPass(renderHandle, _glowHorizontal.Texture, _glow, _blurVertical);
        _shader?.SetParameter("glowMap", _glow.Texture);
    }

    private void RunPass(IRenderHandle renderHandle, Texture source, IRenderTexture target, ShaderInstance shader)
    {
        _passSource = source;
        _passShader = shader;
        _passSize = target.Size;
        renderHandle.RenderInRenderTarget(target, _drawPass, Color.Black);
        _passSource = null;
        _passShader = null;
    }

    private void DrawPass()
    {
        if (_renderHandle is not { } renderHandle || _passSource == null)
            return;

        ResetHandle(renderHandle);
        var handle = renderHandle.DrawingHandleScreen;
        handle.UseShader(_passShader);
        handle.DrawTextureRect(_passSource, UIBox2.FromDimensions(Vector2.Zero, _passSize));
        handle.UseShader(null);
    }

    private static void ResetHandle(IRenderHandle renderHandle)
    {
        var handle = renderHandle.DrawingHandleScreen;
        handle.SetTransform(Matrix3x2.Identity);
        handle.Modulate = Color.White;
        renderHandle.SetScissor(null);
    }

    private void EnsureTarget([NotNull] ref IRenderTexture? target, Vector2i size)
    {
        if (target != null && target.Size == size)
            return;

        target?.Dispose();
        target = _clyde.CreateRenderTarget(
            size,
            new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb),
            new TextureSampleParameters { Filter = true },
            nameof(ShaderContainer));
    }

    protected override void RenderChildOverride(ref ControlRenderArguments args, int childIndex, Vector2i position)
    {
        // already drawn in Draw
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();

        _target?.Dispose();
        _target = null;
        _glowHorizontal?.Dispose();
        _glowHorizontal = null;
        _glow?.Dispose();
        _glow = null;
    }

    private void UpdateParameters(Vector2i size, float glowIntensity)
    {
        if (_shader == null)
            return;

        var reducedMotion = _config.GetCVar(CCVars.ReducedMotion);

        _shader.SetParameter("screenSize", (Vector2) size);
        _shader.SetParameter("uiScale", UIScale);
        _shader.SetParameter("motion", reducedMotion ? 0f : 1f);
        _shader.SetParameter("glowIntensity", glowIntensity);
        _shader.SetParameter("accentColor", StylePropertyDefault(DeviceStyle.PropertyReadoutOn, Color.White));
        _shader.SetParameter("glassColor", StylePropertyDefault(DeviceStyle.PropertyGlass, Color.Black));
    }
}
