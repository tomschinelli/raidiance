using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The body of each Enemy in a Level. It moves the Enemy and shows it to all players.
/// </summary>
/// <remarks>
/// <para>You put an Enemy in a Level by hand, and it starts in the direction in which you turned it. The Host moves the
/// body and sends its position and direction to all players. The <see cref="Shared.Figure"/> is the part that the
/// players see.</para>
/// <para>This class does not know what the Enemy wants to do. Each type of Enemy, such as <see cref="Stalker"/>, tells
/// it that with an <see cref="Intent"/>.</para>
/// </remarks>
public abstract partial class Enemy : CharacterBody2D, ICharacter, ISensing
{
    [Export] private Figure _figure = null!;

    /// <summary>What everyone sees of it, which glides after the body.</summary>
    public Figure Figure => _figure;

    /// <summary>The direction it faces according to the host, in radians.</summary>
    [Export] public float Aim { get; private set; }

    public Vector2 Centre => GlobalPosition;

    public abstract float FieldOfViewInDegrees { get; }

    public bool IsLightAverse => true;

    /// <summary>What it is doing, in a few words for the debug view. Only the host's knows.</summary>
    public abstract string State { get; }

    /// <summary>Where it last saw or Sensed someone, for the debug view, or nothing once it has Searched there. Only the host's knows.</summary>
    public abstract Vector2? Sighting { get; }

    public abstract void Sense(NoiseMade noise);

    /// <summary>Called on the host only, once every physics tick.</summary>
    protected abstract Intent Decide(IReadOnlyCollection<Raider> raiders, float seconds);

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        Aim = GlobalRotation;
        _figure.ShowAt(GlobalPosition, Aim);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Game.Of(this).LevelOverseer is not { } levelOverseer)
        {
            return;
        }

        var intent = Decide(Raider.All.Members(GetTree()), (float)delta);
        Aim = intent.Aim;
        Velocity = intent.Velocity + PushFromOthers(levelOverseer, intent.Velocity, (float)delta);
        this.SlideUnlessStill();
    }

    public override void _Process(double delta) => _figure.GlideTo(GlobalPosition, Aim, (float)delta);

    /// <summary>Nothing where it would push it into a Hurt Radius.</summary>
    private Vector2 PushFromOthers(LevelOverseer levelOverseer, Vector2 velocity, float seconds)
    {
        var push = Crowding.PushApart(Centre, OtherEnemies().Select(enemy => enemy.Centre));
        return !push.IsZeroApprox() && levelOverseer.IsStepIntoHurtRadius(Centre, Centre + (velocity + push) * seconds)
            ? Vector2.Zero
            : push;
    }

    private IEnumerable<Enemy> OtherEnemies() => Characters().OfType<Enemy>().Where(enemy => enemy != this);

    private IReadOnlyList<ICharacter> Characters() => ICharacter.All.Members(GetTree());
}
