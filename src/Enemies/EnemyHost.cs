using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The part of an <see cref="Enemy"/> that is only on the computer of the Host. It moves the Enemy, and keeps it away
/// from other Enemies.
/// </summary>
/// <remarks>
/// This class does not know what the Enemy wants to do. Each type of Enemy has its own class for that, such as
/// <see cref="StalkerHost"/>, which tells it with an <see cref="Intent"/>.
/// </remarks>
public abstract class EnemyHost
{
    private readonly Enemy _enemy;

    protected EnemyHost(Enemy enemy)
    {
        _enemy = enemy;
        Game = Game.Of(enemy);
    }

    /// <summary>What it is doing, in a few words for the debug view. Only the host knows.</summary>
    public abstract string State { get; }

    /// <summary>Where it last saw or Sensed someone, for the debug view, or nothing once it has Searched there. Only the host knows.</summary>
    public abstract Vector2? Sighting { get; }

    protected Game Game { get; }

    // Not kept, because the Level is ready before the Game has its rules.
    protected GameHost Rules => Game.Host!;

    /// <summary>For the Enemy to call in each physics tick.</summary>
    public void DecideAndMove(float seconds)
    {
        var intent = Decide(Raider.All.Members(_enemy.GetTree()), seconds);
        _enemy.Aim = intent.Aim;
        _enemy.Velocity = intent.Velocity + PushFromOthers(intent.Velocity, seconds);
        _enemy.SlideUnlessStill();
    }

    public abstract void Sense(NoiseMade noise);

    protected abstract Intent Decide(IReadOnlyCollection<Raider> raiders, float seconds);

    // --- Helpers ---

    /// <summary>Nothing where it would push it into a Hurt Radius.</summary>
    private Vector2 PushFromOthers(Vector2 velocity, float seconds)
    {
        var push = Crowding.PushApart(_enemy.Centre, OtherEnemies().Select(enemy => enemy.Centre));
        var isIntoHurtRadius = !push.IsZeroApprox()
            && Rules.LevelOverseer.IsStepIntoHurtRadius(_enemy.Centre, _enemy.Centre + (velocity + push) * seconds);
        return isIntoHurtRadius ? Vector2.Zero : push;
    }

    private IEnumerable<Enemy> OtherEnemies() =>
        ICharacter.All.Members(_enemy.GetTree()).OfType<Enemy>().Where(enemy => enemy != _enemy);
}
