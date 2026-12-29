using Godot;
using Raidiance.Enemies;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>
/// A dummy in the test Room with the grid of a Stalker, to try out the grid without being attacked. It stands still,
/// never Strikes, and Light does not hurt it.
/// </summary>
/// <remarks>
/// It is a character, so the rules can tell who sees it. <see cref="EnemyGridDisplay"/> shows its grid.
/// </remarks>
public partial class PracticeDummy : StaticBody2D, ICharacter
{
    [Export] private CollisionShape2D _body = null!;
    [Export] private EnemyGridDisplay _gridDisplay = null!;

    private readonly EnemyGrid _grid = new(StalkerPatterns.Stalker);

    public Vector2 Centre => GlobalPosition;

    public float Aim => 0;

    public float FieldOfViewInDegrees => 0;

    public bool IsLightAverse => false;

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        _gridDisplay.Prepare(this, ((CircleShape2D)_body.Shape).Radius, _grid);
    }
}
