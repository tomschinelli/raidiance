using Godot;
using Raidiance.Sight;

namespace Raidiance.Raiders;

/// <summary>
/// Draws the small crosshair at the mouse, where the player aims. The player also sees it in Darkness.
/// </summary>
/// <remarks>
/// It does not show if a Shot hits. <see cref="OwnPlayer"/> adds it only for the player at this computer. While the
/// <see cref="Menus.RaidMenu"/> is open, the mouse pointer shows instead.
/// </remarks>
public partial class Crosshair : CanvasLayer
{
    private const float Gap = 3;
    private const float Tick = 4;
    private const float Width = 1;

    private static readonly Color Dim = new(1, 1, 1, 0.35f);

    private readonly Node2D _drawing = new();

    public override void _Ready()
    {
        Layer = LineOfSight.LayerAboveTheCover;
        _drawing.Draw += DrawCross;
        AddChild(_drawing);
        MakeWayForPointer(Game.Of(this).IsMenuOpen);
    }

    public override void _ExitTree() => Input.MouseMode = Input.MouseModeEnum.Visible;

    public override void _Process(double delta)
    {
        var isMenuOpen = Game.Of(this).IsMenuOpen;
        if (Visible == isMenuOpen)
        {
            MakeWayForPointer(isMenuOpen);
        }

        _drawing.Position = _drawing.GetViewport().GetMousePosition();
    }

    private void MakeWayForPointer(bool makesWay)
    {
        Visible = !makesWay;
        Input.MouseMode = makesWay ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;
    }

    private void DrawCross()
    {
        foreach (var direction in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
        {
            _drawing.DrawLine(direction * Gap, direction * (Gap + Tick), Dim, Width);
        }
    }
}
