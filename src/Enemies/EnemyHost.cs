using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The part of an <see cref="Enemy"/> that is only on the computer of the Host. It moves the Enemy, and keeps it away
/// from other Enemies.
/// </summary>
/// <remarks>
/// This class does not know what the Enemy wants to do. Each type of Enemy has a controller for that, such as
/// <see cref="StalkerAiController"/>, which tells it with an <see cref="Intent"/>. A class such as
/// <see cref="StalkerHost"/> adds what only that type of Enemy does.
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

    /// <summary>For the Enemy to call in each physics tick.</summary>
    public abstract void MoveAndAct(float seconds);

    public abstract void Sense(NoiseMade noise);

    protected void Move(Intent intent, float seconds)
    {
        _enemy.Aim = intent.Aim;
        _enemy.Velocity = intent.Velocity + PushFromOthers(intent.Velocity, seconds);
        _enemy.SlideUnlessStill();
    }

    // --- Helpers ---

    /// <summary>Nothing where it would push it into a Hurt Radius.</summary>
    private Vector2 PushFromOthers(Vector2 velocity, float seconds)
    {
        var push = Crowding.PushApart(_enemy.Centre, OtherEnemies().Select(enemy => enemy.Centre));
        var next = _enemy.Centre + (velocity + push) * seconds;
        var isIntoHurtRadius = !push.IsZeroApprox()
            && Game.Host!.LevelOverseer.IsStepIntoHurtRadius(_enemy.Centre, next);
        return isIntoHurtRadius ? Vector2.Zero : push;
    }

    private IEnumerable<Enemy> OtherEnemies() =>
        ICharacter.All.Members(_enemy.GetTree()).OfType<Enemy>().Where(enemy => enemy != _enemy);
}
