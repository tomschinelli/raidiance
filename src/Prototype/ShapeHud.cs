using Godot;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. Shows a player the shape of their own <see cref="Banelamp"/> at the bottom right of the screen, on a grid
/// as large as that of an Enemy. The numbers below it are the keys of the Modes.
/// </summary>
public partial class ShapeHud : CanvasLayer
{
    private const int FontSize = 11;

    private static readonly Color Plate = new(0.06f, 0.04f, 0.09f, 0.8f);
    private static readonly Color EmptyCell = new(1, 1, 1, 0.07f);
    private static readonly Color OtherNumber = new(1, 1, 1, 0.6f);

    private readonly Node2D _drawing = new() { Name = "Drawing" };
    private (BanelampKind Kind, int Mode, Color Colour, GridOnScreen Grid)? _shown;

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        _drawing.Draw += DrawShape;
        AddChild(_drawing);
    }

    /// <param name="kind">Nothing hides it.</param>
    public void ShowShape(BanelampKind? kind, int mode, Color colour, int gridSize)
    {
        var grid = GridOnScreen.AtBottomRight(GetViewport(), gridSize, fromRight: 0);
        (BanelampKind, int, Color, GridOnScreen)? shape = kind is { } known ? (known, mode, colour, grid) : null;
        if (shape != _shown)
        {
            _shown = shape;
            _drawing.QueueRedraw();
        }
    }

    // --- Helpers ---

    private void DrawShape()
    {
        if (_shown is not var (kind, mode, colour, grid))
        {
            return;
        }

        var plate = new Rect2(grid.Corner, grid.Side, grid.Side + GridOnScreen.NumbersHeight);
        _drawing.DrawRect(plate.Grow(GridOnScreen.Border), Plate);
        for (var x = 0; x < grid.GridSize; x++)
        {
            for (var y = 0; y < grid.GridSize; y++)
            {
                _drawing.DrawRect(grid.BoxOf(new Vector2I(x, y)), EmptyCell);
            }
        }

        foreach (var cell in BanelampShapes.CellsOf(kind, mode, grid.GridSize))
        {
            _drawing.DrawRect(grid.BoxOf(cell), colour.Lightened(0.25f));
        }

        DrawNumbers(grid, BanelampShapes.ModesOf(kind), mode, colour.Lightened(0.4f));
    }

    private void DrawNumbers(GridOnScreen grid, int modes, int chosen, Color colour)
    {
        var width = grid.Side / modes;
        var below = grid.Corner + Vector2.Down * grid.Side;
        // A box, as on the panel. In a colour alone, such a small number is easy to miss.
        _drawing.DrawRect(new Rect2(below + new Vector2(chosen * width, GridOnScreen.Border), width - grid.Gap, GridOnScreen.NumbersHeight), colour);
        for (var mode = 0; mode < modes; mode++)
        {
            _drawing.DrawString(ThemeDB.FallbackFont, below + new Vector2(mode * width, GridOnScreen.NumbersHeight), $"{mode + 1}",
                HorizontalAlignment.Center, width, FontSize, mode == chosen ? Colors.Black : OtherNumber);
        }
    }
}
