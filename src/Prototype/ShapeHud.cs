using Godot;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. Shows a player the shape of their own <see cref="Banelamp"/> at the bottom right of the screen, on a grid
/// as large as that of an Enemy. The numbers below it are the keys of the Modes.
/// </summary>
public partial class ShapeHud : CanvasLayer
{
    // The grid of an Enemy next to it has the same size, so that one can compare the two.
    public const float CellSize = 8;
    public const float Gap = 1;
    public const float Border = 3;
    public const float SideOfGrid = BanelampShapes.GridSize * CellSize;

    private const float Margin = 16;
    private const int FontSize = 11;
    private const float NumbersHeight = 16;

    private static readonly Color Plate = new(0.06f, 0.04f, 0.09f, 0.8f);
    private static readonly Color EmptyCell = new(1, 1, 1, 0.07f);
    private static readonly Color OtherNumber = new(1, 1, 1, 0.6f);

    /// <summary>From the top left of its grid to the bottom right of the screen.</summary>
    public static Vector2 GridFromCorner => new(Margin + SideOfGrid, Margin + SideOfGrid + NumbersHeight);

    private readonly Node2D _drawing = new() { Name = "Drawing" };
    private (BanelampKind Kind, int Mode, Color Colour)? _shown;

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        _drawing.Draw += DrawShape;
        AddChild(_drawing);
    }

    public override void _Process(double delta) =>
        _drawing.Position = _drawing.GetViewportRect().Size - Vector2.One * (Margin + SideOfGrid);

    /// <param name="kind">Nothing hides it.</param>
    public void ShowShape(BanelampKind? kind, int mode, Color colour)
    {
        (BanelampKind, int, Color)? shape = kind is { } known ? (known, mode, colour) : null;
        if (shape != _shown)
        {
            _shown = shape;
            _drawing.QueueRedraw();
        }
    }

    // --- Helpers ---

    private void DrawShape()
    {
        if (_shown is not var (kind, mode, colour))
        {
            return;
        }

        var grid = Vector2.Up * NumbersHeight;
        _drawing.DrawRect(new Rect2(grid, SideOfGrid, SideOfGrid + NumbersHeight).Grow(Border), Plate);
        for (var x = 0; x < BanelampShapes.GridSize; x++)
        {
            for (var y = 0; y < BanelampShapes.GridSize; y++)
            {
                DrawCell(grid, new Vector2I(x, y), EmptyCell);
            }
        }

        foreach (var cell in BanelampShapes.CellsOf(kind, mode))
        {
            DrawCell(grid, cell, colour.Lightened(0.25f));
        }

        DrawNumbers(BanelampShapes.ModesOf(kind), mode, colour.Lightened(0.4f));
    }

    private void DrawCell(Vector2 grid, Vector2I cell, Color colour) =>
        _drawing.DrawRect(new Rect2(grid + (Vector2)cell * CellSize, Vector2.One * (CellSize - Gap)), colour);

    private void DrawNumbers(int modes, int chosen, Color colour)
    {
        var width = SideOfGrid / modes;
        // A box, as on the panel. In a colour alone, such a small number is easy to miss.
        _drawing.DrawRect(new Rect2(chosen * width, SideOfGrid + Border - NumbersHeight, width - Gap, NumbersHeight), colour);
        for (var mode = 0; mode < modes; mode++)
        {
            _drawing.DrawString(ThemeDB.FallbackFont, new Vector2(mode * width, SideOfGrid), $"{mode + 1}",
                HorizontalAlignment.Center, width, FontSize, mode == chosen ? Colors.Black : OtherNumber);
        }
    }
}
