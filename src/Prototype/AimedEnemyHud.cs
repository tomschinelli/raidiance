using System.Linq;
using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. Shows a player the grid of the Enemy that they aim at, next to their own shape at the bottom right of the
/// screen, and puts a mark on that Enemy.
/// </summary>
/// <remarks>
/// It goes by where the player aims, not by the shaking beam. It also stays with an Enemy for a moment, so that it does
/// not flicker.
/// </remarks>
public partial class AimedEnemyHud : CanvasLayer
{
    // How far beside the line to the crosshair an Enemy may be, whichever is more.
    private const float BesideInTiles = 0.9f;
    private const float BesideInDegrees = 10;

    // How much closer to the crosshair another Enemy has to be.
    private const float CloserInTiles = 0.75f;
    private const float SecondsUntilNone = 0.6f;
    private const float SecondsUntilOther = 0.2f;

    private const float BetweenGrids = 12;
    private const float MarkGapInPixels = 5;
    private const float MarkWidth = 1.5f;
    private const float EnemyRadiusInPixels = 16;
    private const float DummyRadiusInPixels = 20;

    private static readonly Color Plate = new(0.06f, 0.04f, 0.09f, 0.85f);
    private static readonly Color HiddenCell = new(0.24f, 0.26f, 0.3f);
    private static readonly Color EmptyCell = new(1, 1, 1, 0.05f);
    private static readonly Color Mark = new(1, 0.85f, 0.55f, 0.75f);

    private readonly Node2D _drawing = new() { Name = "Drawing" };
    private Stalker? _aimed;
    private float _secondsNotAimed;
    private PrototypeOptions _options = null!;
    private (BanelampKind Kind, int Mode)? _ownShape;

    /// <summary>For the checks: the name of the Enemy, or nothing.</summary>
    public string AimedName => _aimed?.Name.ToString() ?? "";

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        _options = Game.Of(this).Options;
        _drawing.Draw += DrawAll;
        AddChild(_drawing);
    }

    /// <summary>For each frame.</summary>
    /// <param name="aim">In radians.</param>
    /// <param name="crosshairDistance">From the Raider, in pixels.</param>
    /// <param name="ownShape">Nothing while the Raider has no Banelamp.</param>
    public void ShowFor(
        Raider raider, float aim, float crosshairDistance, (BanelampKind Kind, int Mode)? ownShape, LevelOverseer overseer, float seconds)
    {
        _ownShape = ownShape;
        ChooseAimed(raider, aim, crosshairDistance, overseer, seconds);
        _drawing.QueueRedraw();
    }

    // --- Helpers ---

    private void ChooseAimed(Raider raider, float aim, float crosshairDistance, LevelOverseer overseer, float seconds)
    {
        if (_aimed is not null && !IsInstanceValid(_aimed))
        {
            _aimed = null;
        }

        var crosshair = raider.Centre + Vector2.FromAngle(aim) * crosshairDistance;
        float Away(Stalker enemy) => enemy.Centre.DistanceTo(crosshair);
        var candidates = ICharacter.All.Members(GetTree()).OfType<Stalker>()
            .Where(enemy => IsAimedAt(enemy.Centre - raider.Centre, aim) && overseer.Sees(raider, enemy))
            .ToArray();
        var best = candidates.MinBy(Away);
        var isStillAimed = _aimed is not null && candidates.Contains(_aimed);
        if (isStillAimed && Away(_aimed!) - Away(best!) < Tiles.ToPixels(CloserInTiles))
        {
            _secondsNotAimed = 0;
            return;
        }

        _secondsNotAimed += seconds;
        if (_aimed is null || _secondsNotAimed > (best is null ? SecondsUntilNone : SecondsUntilOther))
        {
            _aimed = best;
            _secondsNotAimed = 0;
        }
    }

    private static bool IsAimedAt(Vector2 toEnemy, float aim)
    {
        var (ahead, beside) = toEnemy.Rotated(-aim);
        return ahead > 0
            && (Mathf.Abs(beside) <= Tiles.ToPixels(BesideInTiles)
                || Mathf.Abs(Mathf.RadToDeg(Mathf.Atan2(beside, ahead))) <= BesideInDegrees);
    }

    private void DrawAll()
    {
        if (_aimed is null)
        {
            return;
        }

        DrawMark(_aimed);
        var corner = _drawing.GetViewportRect().Size - ShapeHud.GridFromCorner
            + Vector2.Left * (ShapeHud.SideOfGrid + 2 * ShapeHud.Border + BetweenGrids);
        _drawing.DrawRect(new Rect2(corner, Vector2.One * (ShapeHud.SideOfGrid - ShapeHud.Gap)).Grow(ShapeHud.Border), Plate);
        for (var y = 0; y < BanelampShapes.GridSize; y++)
        {
            for (var x = 0; x < BanelampShapes.GridSize; x++)
            {
                DrawCell(corner, new Vector2I(x, y), _aimed.Ward);
            }
        }
    }

    /// <summary>Four corners around it, which stay clear of its body.</summary>
    private void DrawMark(Stalker enemy)
    {
        if (enemy.IsDead)
        {
            return;
        }

        var toScreen = GetViewport().GetCanvasTransform();
        var middle = toScreen * enemy.ShownPosition;
        var radius = enemy.Place.IsDummy ? DummyRadiusInPixels : EnemyRadiusInPixels;
        var half = (radius * StalkerLooks.SizeOf(enemy.Place.Look) + MarkGapInPixels) * toScreen.Scale.X;
        foreach (var side in new Vector2[] { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) })
        {
            var corner = middle + side * half;
            _drawing.DrawLine(corner, corner - new Vector2(side.X * half * 0.4f, 0), Mark, MarkWidth);
            _drawing.DrawLine(corner, corner - new Vector2(0, side.Y * half * 0.4f), Mark, MarkWidth);
        }
    }

    private void DrawCell(Vector2 grid, Vector2I cell, Ward ward)
    {
        var box = new Rect2(grid + (Vector2)cell * ShapeHud.CellSize, Vector2.One * (ShapeHud.CellSize - ShapeHud.Gap));
        var isOpen = ward.IsOpen(cell);
        _drawing.DrawRect(box, isOpen ? EmptyCell : HiddenCell);
        if (PatternToShow(ward, cell, isOpen) is not { } pattern)
        {
            return;
        }

        // The others are darker, so that the one that fits one's own shape stands out where several cross.
        var isOwnShape = (pattern.Kind, pattern.Mode) == _ownShape;
        var colour = _options.ColourOf(pattern.Kind);
        if (isOpen)
        {
            _drawing.DrawRect(box, colour.Darkened(isOwnShape ? 0.15f : 0.5f));
        }

        // It grows from the middle of the cell, and is much brighter than the rest of the Pattern.
        var fill = colour.Lerp(Colors.White, isOwnShape ? 0.85f : 0.7f).Darkened(isOwnShape ? 0 : 0.18f);
        var filled = pattern.FilledShareOf(cell);
        if (filled > 0)
        {
            _drawing.DrawRect(box.Grow(-(1 - filled) * box.Size.X / 2), fill);
        }
    }

    /// <summary>
    /// Where several lie on top of each other, the one that fits one's own shape wins, and then one that is still to fill.
    /// So nothing that is left has holes.
    /// </summary>
    private WardPattern? PatternToShow(Ward ward, Vector2I cell, bool isOpen) => ward.Patterns
        .Where(pattern => pattern.Has(cell) && (isOpen || pattern.IsFilled || ShowsThroughWard(pattern, cell)))
        .OrderByDescending(pattern => (pattern.Kind, pattern.Mode) == _ownShape)
        .ThenBy(pattern => pattern.IsFilled)
        .FirstOrDefault();

    private bool ShowsThroughWard(WardPattern pattern, Vector2I cell) =>
        _options.HiddenFill is HowHiddenFillShows.CellsFill && pattern.FilledShareOf(cell) > 0;
}
