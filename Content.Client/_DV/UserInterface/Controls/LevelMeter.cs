using System.Numerics;
using Content.Client._DV.Stylesheets;
using JetBrains.Annotations;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._DV.UserInterface.Controls;

/// <summary>
/// A bar made out of blocks that light up one by one, like a VU meter.
/// Styled the same way as <see cref="SegmentDisplay"/>.
/// </summary>
[PublicAPI]
public sealed class LevelMeter : Control
{
    private const float BlockGap = 2f;

    /// <summary>
    /// How full the meter is, from 0 to 1.
    /// </summary>
    [ViewVariables]
    public float Level { get; set; }

    /// <summary>
    /// How many blocks the meter is made of.
    /// </summary>
    [ViewVariables]
    public int Blocks { get; set; } = 20;

    public LevelMeter()
    {
        MinSize = new Vector2(40f, 8f);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var on = StylePropertyDefault(DeviceStyle.PropertyReadoutOn, Color.White);
        var off = StylePropertyDefault(DeviceStyle.PropertyReadoutOff, Color.Transparent);

        // round up so tiny amounts still show something
        var lit = (int) MathF.Ceiling(Math.Clamp(Level, 0f, 1f) * Blocks);
        var gap = BlockGap * UIScale;
        var pitch = (PixelWidth + gap) / Blocks;

        for (var i = 0; i < Blocks; i++)
        {
            var left = i * pitch;
            handle.DrawRect(new UIBox2(left, 0f, left + pitch - gap, PixelHeight), i < lit ? on : off);
        }
    }
}
