using Godot;

namespace Raidiance.Raiders;

/// <summary>Where the own Raider aims: small, dim and drawn over everything, Darkness included. It does not show hits.</summary>
public partial class Crosshair : CanvasLayer
{
    // Over the cover that hides what is outside Line of Sight.
    private const int AboveTheCover = 2;
    private const float Gap = 3;
    private const float Tick = 4;
    private const float Width = 1;

    private static readonly Color Dim = new(1, 1, 1, 0.35f);

    private readonly Node2D _drawing = new();

    public override void _Ready()
    {
        Layer = AboveTheCover;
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
