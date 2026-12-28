using System;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Menus;

/// <summary>
/// The small menu over the Raid, which the Esc key or Options on the controller opens and closes. It has the buttons
/// Resume and Leave. The Host also has the button Back to lobby.
/// </summary>
/// <remarks>
/// <para><see cref="Game"/> has one on each computer. The Raid never stops for it, also when a player is alone.</para>
/// <para>While it is open, the <see cref="Raiders.Raider"/> of this player does not move, and
/// <see cref="Raiders.Crosshair"/> makes way for the mouse pointer.</para>
/// <para>It only tells what the player chose, and <see cref="Main"/> does it. The Host first sees a warning,
/// because the Raid ends for everyone when the Host leaves. Back to lobby also ends the Raid for everyone, but the Party
/// stays together.</para>
/// <para>Circle only closes it, so that Circle never opens it in the middle of a fight. <see cref="MenuFocus"/> gives
/// Resume the focus, so that pressing Cross twice does not end the Raid.</para>
/// </remarks>
public partial class RaidMenu : CanvasLayer
{
    private static readonly StringName ToggleAction = "raid_menu";
    private static readonly StringName CloseAction = "raid_menu_close";

    [Export] private Button _resume = null!;
    [Export] private Button _backToLobby = null!;
    [Export] private Button _leave = null!;
    [Export] private Label _warning = null!;
    [Export] private Button _endRaid = null!;

    public event Action? LeaveChosen;

    /// <summary>Only the Host can choose it.</summary>
    public event Action? BackToLobbyChosen;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        Layer = ScreenLayers.RaidMenu;
        Visible = false;
        _resume.Pressed += () => Visible = false;
        _backToLobby.Visible = Multiplayer.IsServer();
        _backToLobby.Pressed += () => BackToLobbyChosen?.Invoke();
        _leave.Pressed += Leave;
        _endRaid.Pressed += () => LeaveChosen?.Invoke();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        var isCircleClosingIt = IsOpen && @event.IsActionPressed(CloseAction);
        if (@event.IsActionPressed(ToggleAction) || isCircleClosingIt)
        {
            Visible = !Visible;
            Warn(false);
            GetViewport().SetInputAsHandled();
        }
    }

    private void Leave()
    {
        if (Multiplayer.IsServer())
        {
            Warn(true);
        }
        else
        {
            LeaveChosen?.Invoke();
        }
    }

    private void Warn(bool warns)
    {
        _warning.Visible = _endRaid.Visible = warns;
        _leave.Visible = !warns;
    }
}
