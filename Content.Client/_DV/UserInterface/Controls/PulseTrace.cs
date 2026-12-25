using System.Numerics;
using Content.Client._DV.Stylesheets;
using JetBrains.Annotations;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Timing;

namespace Content.Client._DV.UserInterface.Controls;

/// <summary>
/// The sweeping heartbeat line of a bedside monitor. Styled the same way as <see cref="SegmentDisplay"/>.
/// </summary>
/// <remarks>
/// This is only set dressing for a state that's already shown elsewhere, there is no simulated heart rate behind it.
/// </remarks>
[PublicAPI]
public sealed class PulseTrace : Control
{
    private const int SampleCount = 320;
    private const float SamplesPerSecond = 100f;
    // size of the gap in front of the sweep, in samples
    private const int SweepGap = 14;

    private const float GridSpacing = 12f;
    private const float GridAlpha = 0.8f;
    private const float GlowAlpha = 0.6f;
    private const float HeadSize = 4f;

    private const float NormalBeatsPerSecond = 1.2f;
    private const float WeakBeatsPerSecond = 2.3f;
    private const float WeakAmplitude = 0.55f;

    // reused so we dont allocate every frame
    private readonly Vector2[] _vertices = new Vector2[SampleCount];
    private readonly float[] _samples = new float[SampleCount];

    private int _cursor;
    private float _pendingSamples;
    private float _phase;

    /// <summary>
    /// The rhythm that's currently being recorded.
    /// </summary>
    [ViewVariables]
    public PulseRhythm Rhythm { get; set; } = PulseRhythm.Flatline;

    /// <summary>
    /// Whether new data is coming in. The trace freezes in place when there isn't.
    /// </summary>
    [ViewVariables]
    public bool Running { get; set; }

    public PulseTrace()
    {
        RectClipContent = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!Running)
            return;

        // lag spike, no point in doing more than one full sweep
        _pendingSamples = MathF.Min(_pendingSamples + args.DeltaSeconds * SamplesPerSecond, SampleCount);

        while (_pendingSamples >= 1f)
        {
            _pendingSamples -= 1f;
            _samples[_cursor] = NextSample();
            _cursor = (_cursor + 1) % SampleCount;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var on = StylePropertyDefault(DeviceStyle.PropertyReadoutOn, Color.White);
        var off = StylePropertyDefault(DeviceStyle.PropertyReadoutOff, Color.Transparent);

        DrawGrid(handle, off.WithAlpha(off.A * GridAlpha));

        // bit below the middle since most of a heartbeat goes up
        var baseline = PixelHeight * 0.65f;
        var amplitude = PixelHeight * 0.55f;
        for (var i = 0; i < SampleCount; i++)
        {
            _vertices[i] = new Vector2(PixelWidth * i / (SampleCount - 1f), baseline - _samples[i] * amplitude);
        }

        if (Running && _cursor > 0)
        {
            var head = new Vector2(HeadSize / 2f * UIScale);
            handle.DrawRect(new UIBox2(_vertices[_cursor - 1] - head, _vertices[_cursor - 1] + head), on);
        }

        // left side is the current sweep, right side is whats left of the last one
        var gap = Running ? SweepGap : 0;
        DrawTrace(handle, _vertices.AsSpan(0, _cursor), on);
        DrawTrace(handle, _vertices.AsSpan(Math.Min(_cursor + gap, SampleCount)), on);
    }

    private static void DrawTrace(DrawingHandleScreen handle, Span<Vector2> vertices, Color color)
    {
        if (vertices.Length < 2)
            return;

        // DrawPrimitives converts to linear twice for some reason, undo one of those
        color = Color.ToSrgb(color);
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, vertices, color);

        // lines are always 1px so just draw it a few more times slightly off
        var glow = color.WithAlpha(color.A * GlowAlpha);
        Offset(vertices, new Vector2(0f, 1f));
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, vertices, glow);
        Offset(vertices, new Vector2(1f, -1f));
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, vertices, glow);
        Offset(vertices, new Vector2(-1f, -1f));
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, vertices, glow);
    }

    private static void Offset(Span<Vector2> vertices, Vector2 offset)
    {
        for (var i = 0; i < vertices.Length; i++)
        {
            vertices[i] += offset;
        }
    }

    private void DrawGrid(DrawingHandleScreen handle, Color color)
    {
        var spacing = GridSpacing * UIScale;

        for (var x = spacing; x < PixelWidth; x += spacing)
        {
            handle.DrawLine(new Vector2(x, 0f), new Vector2(x, PixelHeight), color);
        }

        for (var y = spacing; y < PixelHeight; y += spacing)
        {
            handle.DrawLine(new Vector2(0f, y), new Vector2(PixelWidth, y), color);
        }
    }

    private float NextSample()
    {
        var (beatsPerSecond, amplitude) = Rhythm switch
        {
            PulseRhythm.Normal => (NormalBeatsPerSecond, 1f),
            PulseRhythm.Weak => (WeakBeatsPerSecond, WeakAmplitude),
            _ => (0f, 0f),
        };

        _phase = (_phase + beatsPerSecond / SamplesPerSecond) % 1f;
        return Heartbeat(_phase) * amplitude;
    }

    /// <summary>
    /// Approximates one heartbeat on an ECG by adding up a bell curve for each of its waves.
    /// </summary>
    private static float Heartbeat(float phase)
    {
        return Wave(phase, 0.20f, 0.030f, 0.12f) // P
               + Wave(phase, 0.33f, 0.010f, -0.15f) // Q
               + Wave(phase, 0.36f, 0.013f, 1f) // R
               + Wave(phase, 0.40f, 0.012f, -0.35f) // S
               + Wave(phase, 0.62f, 0.045f, 0.22f); // T
    }

    private static float Wave(float phase, float center, float width, float height)
    {
        var distance = (phase - center) / width;
        return height * MathF.Exp(-distance * distance / 2f);
    }
}

/// <summary>
/// Heart rhythms that a <see cref="PulseTrace"/> can draw.
/// </summary>
public enum PulseRhythm : byte
{
    Flatline,
    Normal,
    Weak,
}
