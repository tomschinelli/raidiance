using Godot;
using Raidiance.Levels;

namespace Raidiance.Sight;

/// <summary>
/// Gives damage to each Enemy that stands in a Hurt Radius. The damage continues until the Enemy goes out.
/// </summary>
/// <remarks>
/// Only the Host has this node. <see cref="LevelOverseer"/> calculates the damage. Light never hurts Raiders. For the
/// damage of a Shot, see <see cref="Burst"/>.
/// </remarks>
public partial class SteadyHurt : Node
{
    // Often enough to feel steady, rarely enough not to flood the connection with what everyone is shown.
    private const float SecondsBetweenHurts = 0.5f;

    private float _secondsSinceHurt;

    public required LevelOverseer LevelOverseer { get; init; }

    public override void _PhysicsProcess(double delta)
    {
        _secondsSinceHurt += (float)delta;
        if (_secondsSinceHurt < SecondsBetweenHurts)
        {
            return;
        }

        var characters = Groups.Characters.Members(GetTree());
        foreach (var (hurtable, amount) in IHurtable.HurtAmong(characters, character => LevelOverseer.HurtTo(character) * _secondsSinceHurt))
        {
            hurtable.Hurt(amount, attacker: null);
        }

        _secondsSinceHurt = 0;
    }
}
