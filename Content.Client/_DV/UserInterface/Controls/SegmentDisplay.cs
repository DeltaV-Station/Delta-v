using System.Numerics;
using Content.Client._DV.Stylesheets;
using JetBrains.Annotations;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._DV.UserInterface.Controls;

/// <summary>
/// A 7-segment display. Colors come from the <see cref="DeviceStyle.PropertyReadoutOn"/> and
/// <see cref="DeviceStyle.PropertyReadoutOff"/> style properties.
/// </summary>
[PublicAPI]
public sealed class SegmentDisplay : Control
{
    // all relative to the digit height
    private const float DigitWidth = 0.5f;
    private const float DigitPitch = 0.78f;
    private const float SegmentThickness = 0.12f;
    private const float SegmentGap = 0.02f;
    private const float Slant = 0.08f;
    private const float Padding = 0.12f;

    private const byte Dash = 0b1000000;

    /// <summary>
    /// Segment patterns for digits 0-9.
    /// Each byte is a bitmask where each bit represents a segment:
    /// <code>
    ///   _      0 (top)
    /// 5|_|1    6 (middle)
    /// 4|_|2    3 (bottom)
    /// </code>
    /// </summary>
    private static readonly byte[] DigitPatterns =
    {
        0b0111111, // 0
        0b0000110, // 1
        0b1011011, // 2
        0b1001111, // 3
        0b1100110, // 4
        0b1101101, // 5
        0b1111101, // 6
        0b0000111, // 7
        0b1111111, // 8
        0b1101111, // 9
    };

    /// <summary>
    /// Where each segment starts and ends, in the same order as the bits of a pattern.
    /// </summary>
    private static readonly (Vector2 Start, Vector2 End)[] Segments =
    {
        (new Vector2(0f, 0f), new Vector2(DigitWidth, 0f)),
        (new Vector2(DigitWidth, 0f), new Vector2(DigitWidth, 0.5f)),
        (new Vector2(DigitWidth, 0.5f), new Vector2(DigitWidth, 1f)),
        (new Vector2(0f, 1f), new Vector2(DigitWidth, 1f)),
        (new Vector2(0f, 0.5f), new Vector2(0f, 1f)),
        (new Vector2(0f, 0f), new Vector2(0f, 0.5f)),
        (new Vector2(0f, 0.5f), new Vector2(DigitWidth, 0.5f)),
    };

    // reused so we dont allocate every frame
    private readonly Vector2[] _vertices = new Vector2[6];

    private byte[] _patterns = new byte[4];
    private bool[] _points = new bool[4];
    private string _text = string.Empty;
    private float _digitHeight = 24f;

    /// <summary>
    /// What to show, aligned to the right. Supports digits, dashes, spaces and decimal points.
    /// Anything that doesn't fit is shown as a row of dashes, since cutting digits off would show a wrong value.
    /// </summary>
    [ViewVariables]
    public string Text
    {
        get => _text;
        set
        {
            if (_text == value)
                return;

            _text = value;
            UpdatePatterns();
        }
    }

    /// <summary>
    /// How many digits the display has. Decimal points don't take up a digit.
    /// </summary>
    [ViewVariables]
    public int DigitCount
    {
        get => _patterns.Length;
        set
        {
            if (_patterns.Length == value)
                return;

            _patterns = new byte[value];
            _points = new bool[value];
            UpdatePatterns();
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Height of a single digit, in virtual pixels.
    /// </summary>
    [ViewVariables]
    public float DigitHeight
    {
        get => _digitHeight;
        set
        {
            _digitHeight = value;
            InvalidateMeasure();
        }
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var width = (DigitCount - 1) * DigitPitch + DigitWidth + Slant + Padding * 3f;
        return new Vector2(width, 1f + Padding * 2f) * _digitHeight;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var on = StylePropertyDefault(DeviceStyle.PropertyReadoutOn, Color.White);
        var off = StylePropertyDefault(DeviceStyle.PropertyReadoutOff, Color.Transparent);

        for (var i = 0; i < _patterns.Length; i++)
        {
            var origin = new Vector2(Padding + i * DigitPitch, Padding);

            for (var segment = 0; segment < Segments.Length; segment++)
            {
                var lit = (_patterns[i] & (1 << segment)) != 0;
                DrawSegment(handle, origin, segment, lit ? on : off);
            }

            if (_points[i])
                DrawPoint(handle, origin, on);
        }
    }

    /// <summary>
    /// Draws one segment as a hexagon, for that nice beveled look.
    /// </summary>
    private void DrawSegment(DrawingHandleScreen handle, Vector2 origin, int segment, Color color)
    {
        var (start, end) = Segments[segment];
        var direction = Vector2.Normalize(end - start);
        var along = direction * SegmentThickness / 2f;
        var across = new Vector2(-along.Y, along.X);

        start += origin + direction * SegmentGap;
        end += origin - direction * SegmentGap;

        _vertices[0] = ToPixels(start);
        _vertices[1] = ToPixels(start + along + across);
        _vertices[2] = ToPixels(end - along + across);
        _vertices[3] = ToPixels(end);
        _vertices[4] = ToPixels(end - along - across);
        _vertices[5] = ToPixels(start + along - across);

        // DrawPrimitives converts to linear twice for some reason, undo one of those
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _vertices, Color.ToSrgb(color));
    }

    private void DrawPoint(DrawingHandleScreen handle, Vector2 origin, Color color)
    {
        var center = ToPixels(origin + new Vector2((DigitWidth + DigitPitch) / 2f, 1f));
        var extents = new Vector2(SegmentThickness / 2f * _digitHeight * UIScale);
        handle.DrawRect(new UIBox2(center - extents, center + extents), color);
    }

    private Vector2 ToPixels(Vector2 position)
    {
        position.X += (1f + Padding - position.Y) * Slant;
        return position * _digitHeight * UIScale;
    }

    private void UpdatePatterns()
    {
        Array.Clear(_patterns, 0, _patterns.Length);
        Array.Clear(_points, 0, _points.Length);

        var digit = _patterns.Length - 1;
        for (var i = _text.Length - 1; i >= 0; i--)
        {
            var character = _text[i];

            if (digit < 0)
            {
                ShowOverflow();
                return;
            }

            if (character is '.' or ',')
            {
                _points[digit] = true;
                continue;
            }

            _patterns[digit--] = character switch
            {
                >= '0' and <= '9' => DigitPatterns[character - '0'],
                '-' => Dash,
                _ => 0,
            };
        }
    }

    private void ShowOverflow()
    {
        for (var i = 0; i < _patterns.Length; i++)
        {
            _patterns[i] = Dash;
            _points[i] = false;
        }
    }
}
