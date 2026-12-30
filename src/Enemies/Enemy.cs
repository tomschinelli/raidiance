using Godot;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Enemies;

/// <summary>
/// The body of each Enemy in a Level, as each computer in the Party has it. It shows the Enemy to the player.
/// </summary>
/// <remarks>
/// <para>You put an Enemy in a Level by hand, and it starts in the direction in which you turned it. The Host sends its
/// position and direction to all players. The <see cref="Shared.Figure"/> is the part that the players see.</para>
/// <para><see cref="EnemyHost"/> moves the body and decides what happens to the Enemy. Only the computer of the
/// Host has it.</para>
/// </remarks>
public abstract partial class Enemy : CharacterBody2D, ICharacter, ISensing, IAttackable
{
    [Export] private Figure _figure = null!;
    [Export] private CollisionShape2D _body = null!;

    [Export] public float FieldOfViewInDegrees { get; private set; } = 120;

    /// <summary>What everyone sees of it, which glides after the body.</summary>
    public Figure Figure => _figure;

    /// <summary>The direction it faces according to the host, in radians.</summary>
    [Export] public float Aim { get; set; }

    public Vector2 Centre => GlobalPosition;

    public Vector2 ShownPosition => _figure.ShownPosition;

    public float BodyRadius => ((CircleShape2D)_body.Shape).Radius;

    // PROTOTYPE: no Light hurts an Enemy any more.
    public bool IsLightAverse => false;

    /// <inheritdoc cref="EnemyHost.State"/>
    public string State => Host?.State ?? "";

    /// <inheritdoc cref="EnemyHost.Sighting"/>
    public Vector2? Sighting => Host?.Sighting;

    /// <summary>Only on the computer of the Host.</summary>
    protected abstract EnemyHost? Host { get; }

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        IAttackable.All.Add(this);
        Aim = GlobalRotation;
        _figure.ShowAt(GlobalPosition, Aim);
    }

    public override void _PhysicsProcess(double delta) => Host?.MoveAndAct((float)delta);

    public override void _Process(double delta) => _figure.GlideTo(GlobalPosition, Aim, (float)delta);

    public void SenseOnHost(NoiseMade noise) => Host?.Sense(noise);
}
