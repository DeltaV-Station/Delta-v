using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.UserInterface.Systems.Storage.Controls;

/// <summary>
/// Workaround for https://github.com/space-wizards/RobustToolbox/issues/7148.
/// </summary>
public sealed partial class StorageWindow
{
    private Control? _arrangedParent;

    protected override void EnteredTree()
    {
        base.EnteredTree();

        // floating windows live in a LayoutContainer, which handles the reposition properly
        if (Parent is null or LayoutContainer)
            return;

        // subscribed after BaseWindow's own handler, so this runs after it moves the window
        _arrangedParent = Parent;
        _arrangedParent.OnResized += InvalidateArrange;
    }

    protected override void ExitedTree()
    {
        if (_arrangedParent != null)
            _arrangedParent.OnResized -= InvalidateArrange;

        _arrangedParent = null;
        base.ExitedTree();
    }
}
