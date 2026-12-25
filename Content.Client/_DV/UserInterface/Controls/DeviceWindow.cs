using System.Linq;
using System.Numerics;
using Content.Client.UserInterface.Controls;
using Robust.Client.UserInterface;

namespace Content.Client._DV.UserInterface.Controls;

/// <summary>
/// A window that looks like a physical device. The close button floats above the casing, since it isn't a part of the device.
/// Meant to be used with a device stylesheet.
/// </summary>
[Virtual]
public class DeviceWindow : FancyWindow
{
    /// <summary>
    /// How much space there is above the casing for the close button.
    /// </summary>
    private const float CloseButtonSpace = 36f;

    public DeviceWindow()
    {
        var casing = new Control { Margin = new Thickness(0, CloseButtonSpace, 0, 0) };
        foreach (var child in Children.ToArray())
        {
            child.Orphan();
            casing.AddChild(child);
        }

        CloseButton.Orphan();
        CloseButton.HorizontalAlignment = HAlignment.Right;
        CloseButton.VerticalAlignment = VAlignment.Top;

        AddChild(casing);
        AddChild(CloseButton);
    }

    protected override bool HasPoint(Vector2 point)
    {
        // dont eat clicks in the empty space around the close button
        if (point.Y < CloseButtonSpace)
            return UIBox2.FromDimensions(CloseButton.Position, CloseButton.Size).Contains(point);

        return base.HasPoint(point);
    }
}
