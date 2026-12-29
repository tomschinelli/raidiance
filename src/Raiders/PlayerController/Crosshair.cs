using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Draws the small crosshair where the player aims: at the mouse, or in front of the Raider while the stick aims. The
/// player also sees it in Darkness.
/// </summary>
/// <remarks>
/// It does not show if an attack hits. <see cref="RaiderPlayerController"/> adds it only for the player at this
/// computer. While the <see cref="Menus.RaidMenu"/> is open, the mouse pointer shows instead.
/// </remarks>
public partial class Crosshair : CanvasLayer
{
    private const float Gap = 3;
    private const float Tick = 4;
    private const float Width = 1;

    private static readonly Color Dim = new(1, 1, 1, 0.35f);

    private readonly Node2D _drawing = new();
    private Vector2? _spot;

    // PROTOTYPE: also over the panel.
    private bool NeedsPointer => Game.Of(this) is { IsMenuOpen: true } or { OptionsPanel.IsUnderMouse: true };

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        _drawing.Draw += DrawCross;
        AddChild(_drawing);
        MakeWayForPointer(NeedsPointer);
    }

    public override void _ExitTree() => Input.MouseMode = Input.MouseModeEnum.Visible;

    public override void _Process(double delta)
    {
        if (Visible == NeedsPointer)
        {
            MakeWayForPointer(NeedsPointer);
        }

        var viewport = GetViewport();
        _drawing.Position = _spot is { } spot ? viewport.GetCanvasTransform() * spot : viewport.GetMousePosition();
    }

    /// <param name="spot">Where in the Level it shows, or nothing to show it at the mouse.</param>
    public void PointAt(Vector2? spot) => _spot = spot;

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
