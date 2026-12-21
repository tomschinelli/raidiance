using System.Linq;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Sight;

/// <summary>
/// On the host only: Light hurts the light-averse inside a Hurt Radius a little at a time, for as long as
/// they stay there. Raiders are never hurt.
/// </summary>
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

        var characters = GetTree().GetNodesInGroup(Groups.Characters).Cast<ICharacter>();
        foreach (var (hurtable, amount) in IHurtable.HurtAmong(characters, character => LevelOverseer.HurtTo(character) * _secondsSinceHurt))
        {
            hurtable.Hurt(amount);
        }

        _secondsSinceHurt = 0;
    }
}
