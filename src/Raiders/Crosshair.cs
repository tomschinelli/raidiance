using Godot;
using Raidiance.Sight;

namespace Raidiance.Raiders;

/// <summary>
/// Draws the small crosshair at the mouse, where the player aims. The player also sees it in Darkness.
/// </summary>
/// <remarks>
/// It does not show if a Shot hits. <see cref="Raider"/> adds it only for the player at this computer.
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
        Input.MouseMode = Input.MouseModeEnum.Hidden;
    }

    public override void _ExitTree() => Input.MouseMode = Input.MouseModeEnum.Visible;

    public override void _Process(double delta) => _drawing.Position = _drawing.GetViewport().GetMousePosition();

    private void DrawCross()
    {
        foreach (var direction in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
        {
            _drawing.DrawLine(direction * Gap, direction * (Gap + Tick), Dim, Width);
        }
    }
}
