using System.Linq;
using Godot;

namespace Raidiance.Menus;

/// <summary>
/// Makes sure that a player can use a menu with the controller. While the menu shows, one of its buttons always has
/// the focus, so Cross has a button to press.
/// </summary>
/// <remarks>
/// It is a node in the scene of the menu. If nothing has the focus, the first button of its list that the player can
/// see and press gets it. This happens when the menu opens, and when a press hides or disables the button that had it.
/// The focus of a text field stays where it is.
/// </remarks>
public partial class MenuFocus : Node
{
    /// <summary>All buttons of the menu. The first one that a player can press gets the focus.</summary>
    [Export] private Button[] _buttonsInOrder = [];

    public override void _Process(double delta)
    {
        foreach (var button in _buttonsInOrder)
        {
            // Otherwise Godot leaves the focus on a disabled button, and also moves it there.
            button.FocusMode = button.Disabled ? Control.FocusModeEnum.None : Control.FocusModeEnum.All;
        }

        if (GetViewport().GuiGetFocusOwner() is null)
        {
            _buttonsInOrder.FirstOrDefault(button => button.IsVisibleInTree() && !button.Disabled)?.GrabFocus();
        }
    }
}
