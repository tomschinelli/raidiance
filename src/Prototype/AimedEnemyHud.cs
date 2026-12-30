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

    private const float MarkGapInPixels = 5;
    private const float MarkWidth = 1.5f;
    private const float EnemyRadiusInPixels = 16;
    private const float DummyRadiusInPixels = 20;

    private static readonly Color Plate = new(0.06f, 0.04f, 0.09f, 0.85f);
    private const float FlickersPerSecond = 7;

    // How much a cell grows while the grid lights up, as a share of its size.
    private const float WideGlowGrowth = 0.4f;
    private const float NarrowGlowGrowth = 0.1f;

    // The same as in the prototypes enemy-grid and staggering, where the makers liked how a grid opens.
    private static readonly Color HiddenCell = new(0.2f, 0.15f, 0.28f);
    private static readonly Color FlickeringCell = new(0.62f, 0.55f, 0.75f);
    private static readonly Color CellToFill = new(0.86f, 0.95f, 1);
    private static readonly Color FilledCell = new(1, 0.72f, 0.15f);
    private static readonly Color BorderInBeam = new(1, 0.9f, 0.7f);
    private static readonly Color Mark = new(1, 0.85f, 0.55f, 0.75f);

    private readonly Node2D _drawing = new() { Name = "Drawing" };
    private Stalker? _aimed;
    private float _secondsNotAimed;
    private float _clock;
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
        _clock += seconds;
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
        var ward = _aimed.Ward;
        var grid = GridOnScreen.AtBottomRight(GetViewport(), ward.GridSize, fromRight: 1);
        DrawPlate(grid, ward, _aimed.WardOpening.Glow);
        var patterns = InOrderToShow(ward);
        for (var y = 0; y < grid.GridSize; y++)
        {
            for (var x = 0; x < grid.GridSize; x++)
            {
                DrawCell(grid, new Vector2I(x, y), ward, patterns, _aimed.WardOpening.Glow);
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

    private void DrawPlate(GridOnScreen grid, Ward ward, float glow)
    {
        var plate = new Rect2(grid.Corner, Vector2.One * (grid.Side - grid.Gap)).Grow(GridOnScreen.Border);
        _drawing.DrawRect(plate, Plate);
        if (ward.Effect.HasFlag(LampEffect.InFocus))
        {
            _drawing.DrawRect(plate, BorderInBeam, filled: false, width: grid.Gap);
        }

        if (glow > 0)
        {
            _drawing.DrawRect(plate, Colors.White with { A = glow }, filled: false, width: 2 * grid.Gap);
        }
    }

    /// <summary>
    /// Where several lie on top of each other, the first one shows: one that is still to fill, and then the one that fits
    /// one's own shape. So nothing that is left has holes. The others are darker, but only while one of them fits.
    /// </summary>
    private (WardPattern Pattern, Color ToFill)[] InOrderToShow(Ward ward)
    {
        bool IsOwnShape(WardPattern pattern) => (pattern.Kind, pattern.Mode) == _ownShape;
        var canFillOne = ward.Patterns.Any(pattern => IsOwnShape(pattern) && !pattern.IsFilled);
        Color ToFill(WardPattern pattern)
        {
            var colour = _options.HasOwnColours ? _options.ColourOf(pattern.Kind).Lerp(CellToFill, 0.2f) : CellToFill;
            return canFillOne && !IsOwnShape(pattern) ? colour.Darkened(0.5f) : colour;
        }

        return
        [
            .. ward.Patterns
                .OrderBy(pattern => pattern.IsFilled)
                .ThenByDescending(IsOwnShape)
                .Select(pattern => (pattern, ToFill(pattern))),
        ];
    }

    private void DrawCell(GridOnScreen grid, Vector2I cell, Ward ward, (WardPattern Pattern, Color ToFill)[] patterns, float glow)
    {
        var box = grid.BoxOf(cell);
        var isOpen = ward.IsOpen(cell);
        if (!isOpen)
        {
            _drawing.DrawRect(box, ward.IsFlickering(cell) && IsBrightNow(cell) ? FlickeringCell : HiddenCell);
        }

        // Not with LINQ, because a grid can have 441 cells in each frame.
        foreach (var (pattern, toFill) in patterns)
        {
            if (pattern.Has(cell) && (isOpen || pattern.IsFilled || ShowsThroughWard(pattern, cell)))
            {
                DrawPatternCell(box, pattern.FilledShareOf(cell), isOpen ? toFill : null, isOpen ? glow : 0);
                return;
            }
        }
    }

    /// <param name="toFill">Nothing while the Ward hides the cell. Then only what is filled shows.</param>
    private void DrawPatternCell(Rect2 box, float filled, Color? toFill, float glow)
    {
        if (toFill is { } colour && filled < 1)
        {
            _drawing.DrawRect(box, colour);
        }

        // It grows from the middle of the cell.
        if (filled > 0)
        {
            _drawing.DrawRect(box.Grow(-(1 - filled) * box.Size.X / 2), FilledCell);
        }
        else if (glow > 0)
        {
            _drawing.DrawRect(box.Grow(WideGlowGrowth * box.Size.X), Colors.White with { A = 0.3f * glow });
            _drawing.DrawRect(box.Grow(NarrowGlowGrowth * box.Size.X), Colors.White with { A = 0.8f * glow });
        }
    }

    /// <summary>About 3 of 5 cells are bright, and others each time.</summary>
    private bool IsBrightNow(Vector2I cell)
    {
        // Mixed after each number, or one would see stripes.
        static uint Mix(uint number)
        {
            number = (number ^ (number >> 16)) * 0x45d9f3b;
            return number ^ (number >> 16);
        }

        var step = (uint)(_clock * FlickersPerSecond);
        return Mix(Mix(Mix(step + 1) + (uint)cell.X) + (uint)cell.Y) % 5 < 3;
    }

    private bool ShowsThroughWard(WardPattern pattern, Vector2I cell) =>
        _options.HiddenFill is HowHiddenFillShows.CellsFill && pattern.FilledShareOf(cell) > 0;
}
