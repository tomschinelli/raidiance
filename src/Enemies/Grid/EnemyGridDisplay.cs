using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Draws the grid of an Enemy upright above it. The player at this computer sees it only while their own Raider sees
/// the Enemy. While Light reveals it, dots flicker in it, with <see cref="GridFlicker"/>. When all of it is revealed,
/// it lights up once with a sound, which tells the players to attack.
/// </summary>
/// <remarks>
/// <para>The controller of the player, <see cref="Raiders.RaiderPlayerController"/>, tells it in each frame who looks.
/// Each computer does this for itself.</para>
/// <para>It is in a layer of the screen above the cover of <see cref="LineOfSight"/>. Thus, a grid stays complete when
/// the floor behind it is in Darkness or behind a wall.</para>
/// </remarks>
public partial class EnemyGridDisplay : Node2D
{
    // In pixels of the Level, which are two pixels of the screen each at 1080p.
    private const int CellSpacing = 4;
    private const int GapBetweenCells = 1;
    // Added to the gap between two cells, so that there is room for a line between their Sections.
    private const int ExtraGapBetweenSections = 2;
    private const int GapToEnemy = 6;
    // A little more than the body of a Raider, because the arms reach further out.
    private const int RoomForRaider = 18;
    // Longer than the flicker of the last cell, so that the Pattern is complete when the flash ends.
    private const float FlashSeconds = 0.5f;

    private static readonly Color Backing = new(0.03f, 0.035f, 0.055f, 0.85f);
    private static readonly Color SectionLine = new(0.55f, 0.62f, 0.76f);
    private static readonly Color HiddenCell = new(0.25f, 0.29f, 0.38f);
    // Much darker than the white of a Pattern, so that nobody takes a dot for a revealed cell.
    private static readonly Color FlickerDot = new(0.45f, 0.52f, 0.66f);
    private static readonly Color RevealedPatternCell = Colors.White;
    private static readonly Color FilledCell = new(1, 0.76f, 0.2f);

    /// <summary>The grids of all Enemies in the Level, also those that nobody sees now.</summary>
    public static readonly Group<EnemyGridDisplay> All = new("enemy_grid_displays");

    // At the Enemy and not in the grid, which moves round it.
    [Export] private AudioStreamPlayer2D _revealedSound = null!;

    private ICharacter _enemy = null!;
    private float _enemyRadius;
    private EnemyGrid _grid = null!;
    private GridFlicker _flicker = null!;
    private bool _isLightRevealing;
    private float _secondsOfFlashLeft;

    private int SectionsPerSide => _grid.SizeInCells.X / EnemyGrid.CellsPerSectionSide;

    private Vector2 Size => _grid.SizeInCells * CellSpacing
        + Vector2.One * (GapBetweenCells + (SectionsPerSide - 1) * ExtraGapBetweenSections);

    public override void _Ready()
    {
        Hide();
        All.Add(this);
    }

    public override void _Process(double delta)
    {
        _flicker.Continue((float)delta, _isLightRevealing);
        _secondsOfFlashLeft = Mathf.Max(_secondsOfFlashLeft - (float)delta, 0);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Backing);
        DrawLinesBetweenSections();
        for (var x = 0; x < _grid.SizeInCells.X; x++)
        {
            for (var y = 0; y < _grid.SizeInCells.Y; y++)
            {
                DrawCell(new Vector2I(x, y));
            }
        }

        DrawFlash();
    }

    /// <summary>To be called when the Enemy is ready, before anyone looks.</summary>
    /// <param name="enemyRadius">In pixels, from the middle of the Enemy to its edge.</param>
    public void Prepare(ICharacter enemy, float enemyRadius, EnemyGrid grid)
    {
        _enemy = enemy;
        _enemyRadius = enemyRadius;
        _grid = grid;
        _flicker = new GridFlicker(grid);
    }

    /// <summary>For each frame: shows the grid to the player of this Raider, or hides it.</summary>
    public void ShowIfEnemySeenBy(ICharacter ownRaider, LevelOverseer levelOverseer)
    {
        _isLightRevealing = !_grid.IsRevealed && levelOverseer.IsInLastingLight(_enemy.Centre);
        Visible = levelOverseer.Sees(ownRaider, _enemy);
        if (Visible)
        {
            GlobalPosition = CornerClearOf(ownRaider);
        }
    }

    /// <summary>
    /// Shows the cells that are revealed now without a flicker, for a player who joins and gets them all at once.
    /// </summary>
    public void ShowRevealedCellsAtOnce() => _flicker.ShowRevealedCellsAtOnce();

    /// <summary>
    /// Once, when the last cell is revealed: the sound for everyone near the Enemy, and a flash for a player who sees
    /// the grid now.
    /// </summary>
    public void ShowWholeGridRevealed()
    {
        _revealedSound.Play();
        if (Visible)
        {
            _secondsOfFlashLeft = FlashSeconds;
        }
    }

    // --- Helpers ---

    /// <summary>The top left corner of the grid: above the Enemy, or below it if the Raider stands right above.</summary>
    private Vector2 CornerClearOf(ICharacter raider)
    {
        var left = _enemy.Centre.X - Mathf.Floor(Size.X / 2);
        var above = new Vector2(left, _enemy.Centre.Y - _enemyRadius - GapToEnemy - Size.Y);
        var below = new Vector2(left, _enemy.Centre.Y + _enemyRadius + GapToEnemy);
        var wouldCoverRaider = new Rect2(above, Size).Grow(RoomForRaider).HasPoint(raider.Centre);
        return wouldCoverRaider ? below : above;
    }

    private void DrawLinesBetweenSections()
    {
        const int sectionSpacing = EnemyGrid.CellsPerSectionSide * CellSpacing + ExtraGapBetweenSections;
        for (var section = 1; section < SectionsPerSide; section++)
        {
            // In the middle of the gap between the Sections.
            var offset = section * sectionSpacing - 1;
            DrawRect(new Rect2(offset, 0, 1, Size.Y), SectionLine);
            DrawRect(new Rect2(0, offset, Size.X, 1), SectionLine);
        }
    }

    private void DrawCell(Vector2I cell)
    {
        var sectionsBefore = cell / EnemyGrid.CellsPerSectionSide;
        var corner = cell * CellSpacing + Vector2I.One * GapBetweenCells + sectionsBefore * ExtraGapBetweenSections;
        var size = Vector2I.One * (CellSpacing - GapBetweenCells);
        DrawRect(new Rect2(corner, size), ColourOf(cell));
    }

    /// <summary>White over the whole grid, which fades away.</summary>
    private void DrawFlash()
    {
        if (_secondsOfFlashLeft > 0)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Colors.White with { A = _secondsOfFlashLeft / FlashSeconds });
        }
    }

    /// <summary>A revealed cell outside the Pattern is empty.</summary>
    private Color ColourOf(Vector2I cell) => _grid.StateOf(cell) switch
    {
        _ when _flicker.IsLit(cell) => FlickerDot,
        _ when _flicker.IsStillHiding(cell) => HiddenCell,
        CellState.Hidden => HiddenCell,
        CellState.Filled => FilledCell,
        _ => _grid.IsInPattern(cell) ? RevealedPatternCell : Colors.Transparent,
    };
}
