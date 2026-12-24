using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The Stalker in the Level: its body, its Health, its sounds and its effects.
/// </summary>
/// <remarks>
/// <para>This class does not decide what the Stalker does. <see cref="StalkerMind"/> does that on the computer of the
/// Host. This class then tells all players what they must see and hear.</para>
/// <para>The sounds are important, because players cannot see a Stalker in Darkness. The sound is the only warning
/// there.</para>
/// <para>See <see cref="Enemy"/> for the movement that all Enemies have.</para>
/// </remarks>
public partial class Stalker : Enemy, IHurtable
{
    // Reaches from the edge of the largest Light to its middle, but far less far than a Shot.
    private const float HeardWithinInTiles = 20;

    // So that it does not break off with a click.
    private const float FadeSeconds = 0.3f;

    public const float MaxHealth = 30;

    // Brief, so that it reads as a hit and not as another colour.
    private const float ShowHitSeconds = 0.12f;
    private const float DyingSeconds = 0.4f;

    private static readonly Color HitColour = new(3, 3, 3);

    [Export] private AudioStreamPlayer2D _circlingSound = null!;
    [Export] private AudioStreamPlayer2D _growlSound = null!;
    [Export] private AudioStreamPlayer2D _hitSound = null!;
    [Export] private AudioStreamPlayer2D _deathSound = null!;

    private float _fullVolume;
    private StalkerMind? _mind;
    private EnemyHealth _health = new(MaxHealth);
    private bool _isGone;
    private Vector2 _startingSpot;
    private string _state = "";
    // Remembered, because Godot makes a new object with a finalizer each time it is asked for a name.
    private (ICharacter? Raider, string Name) _noticed = (null, "");

    public override float FieldOfViewInDegrees => StalkerMind.FieldOfViewInDegrees;

    // Kept as text, because a Raider who leaves may be gone before the next decision.
    public override string State => IsDead ? "dead" : _state;

    public override Vector2? Sighting => _mind?.Sighting;

    /// <summary>
    /// What is left of its health according to the host, who tells everyone, those who join late included. It never
    /// goes up, and once it is gone the Stalker stays dead.
    /// </summary>
    [Export] public float HealthLeft { get => _health.Current; private set => _health = new EnemyHealth(value); }

    public bool IsDead => _health.IsDead;

    /// <summary>Whether it circles a Raider according to the host, who tells everyone so that they hear it.</summary>
    [Export] public bool IsCircling { get; private set; }

    public override void _Ready()
    {
        base._Ready();
        _startingSpot = Centre;
        _fullVolume = _circlingSound.VolumeLinear;
        _circlingSound.MaxDistance = Tiles.ToPixels(HeardWithinInTiles);
        _growlSound.MaxDistance = _hitSound.MaxDistance = _deathSound.MaxDistance = Tiles.ToPixels(HeardWithinInTiles);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (IsDead)
        {
            // Also for whoever joined after it died, who never saw it happen.
            Vanish();
            return;
        }

        SoundLikeCircling((float)delta);
    }

    // PROTOTYPE: prototype/staggering.gd keeps the grid and decides what a hit does.
    public Callable PrototypeOnHit { get; set; }

    // How fast it moves about: 1 is as usual, less in a focused beam. Its growl and lunge ignore it.
    public float PrototypeSpeed { get; set; } = 1;

    // Slow motion: 1 is as usual. It slows all that it does, also its growl and lunge, but does not make a Stagger longer.
    public float PrototypeTime { get; set; } = 1;

    // In pixels per second, and gone within a moment.
    private Vector2 _push;

    public void PrototypeStagger(Node by, float seconds, int after)
    {
        ShowHit();
        Mind.PrototypeStagger(this, (ICharacter)by, seconds, after);
    }

    public void PrototypeFlinch(Node by, float seconds)
    {
        ShowHit();
        Mind.PrototypeFlinch((ICharacter)by, seconds);
    }

    public void PrototypeShrugOff(Node by)
    {
        _hitSound.Play();
        Mind.PrototypeNotice((ICharacter)by);
    }

    public void PrototypeStrikeSoon() => Mind.PrototypeStrikeSoon();

    public void PrototypePush(Vector2 pixels) => _push = pixels * PushFade;

    public void PrototypeDie()
    {
        Mind.Leave();
        Die();
    }

    // The push fades by this share of itself per second, so all of it adds up to the pixels that were asked for.
    private const float PushFade = 12;

    public override void Sense(NoiseMade noise) => _mind?.Sense(noise);

    /// <summary>The same as by steady Light. The checks use it, because Godot cannot pass them an <see cref="ICharacter"/>.</summary>
    public void Hurt(float amount) => Hurt(amount, attacker: null);

    /// <summary>
    /// For the host only: every attack by a Raider staggers it, and that Raider becomes the one it goes for. Steady
    /// Light takes health and drives it back, but neither staggers it nor shows as a hit.
    /// </summary>
    public void Hurt(float amount, ICharacter? attacker)
    {
        // PROTOTYPE: only its grid counts, which prototype/enemy_grid.gd keeps. Steady Light does nothing to it.
        if (attacker is null || Game.Of(this).IsDecided)
        {
            return;
        }

        PrototypeOnHit.Call();
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowHit()
    {
        // It no longer means a lunge, which every attack that hurts it stops.
        _growlSound.Stop();
        _hitSound.Play();
        var tween = CreateTween();
        Figure.Modulate = HitColour;
        tween.TweenProperty(Figure, "modulate", Colors.White, ShowHitSeconds);
    }

    /// <summary>The only warning of a Strike in Darkness, so everyone hears it at once and from where it is.</summary>
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Growl() => _growlSound.Play();

    /// <summary>It wound up but does not lunge after all, so there is nothing left to warn of.</summary>
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StopGrowling() => _growlSound.Stop();

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Die()
    {
        Vanish();
        // The news of its health may come first and have hidden it already, so it is shown again to die.
        Figure.Show();
        Figure.Modulate = Colors.White;
        _deathSound.Play();
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(Figure, "modulate:a", 0f, DyingSeconds);
        tween.TweenProperty(Figure, "scale", Vector2.One * 1.6f, DyingSeconds);
        tween.Chain().TweenCallback(Callable.From(Figure.Hide));
    }

    /// <summary>Nothing of it is left to hit, to see or to hear, but its death effect may still play out.</summary>
    private void Vanish()
    {
        if (_isGone)
        {
            return;
        }

        _isGone = true;
        ICharacter.All.Remove(this);
        SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, 0);
        SetPhysicsProcess(false);
        IsCircling = false;
        _circlingSound.Stop();
        _growlSound.Stop();
        // Someone who joined late never sees it die.
        Figure.Hide();
    }

    protected override Intent Decide(IReadOnlyCollection<Raider> raiders, float seconds)
    {
        // PROTOTYPE
        var time = Mind.PrototypeIsStopped ? 1 : PrototypeTime;
        _growlSound.PitchScale = _circlingSound.PitchScale = Mathf.Lerp(0.45f, 1, PrototypeTime);
        if (time < 0.01f)
        {
            // Frozen: it goes on from here once it is let go. Its mind cannot run for zero seconds.
            IsCircling = false;
            return new Intent(Vector2.Zero, Aim);
        }

        var before = Mind.Activity;
        var intent = Mind.Decide(this, raiders, seconds * time);
        var now = Mind.Activity;
        IsCircling = now is StalkerActivity.Circling;
        if (now is StalkerActivity.WindingUp && before is not StalkerActivity.WindingUp)
        {
            Rpc(MethodName.Growl);
        }
        else if (before is StalkerActivity.WindingUp && now is not (StalkerActivity.WindingUp or StalkerActivity.Lunging))
        {
            Rpc(MethodName.StopGrowling);
        }

        if (Mind.Struck is Raider struck)
        {
            struck.TakeStrike(from: GlobalPosition);
        }

        _state = Describe(Mind);
        // PROTOTYPE
        var speed = now is StalkerActivity.Lunging ? 1 : PrototypeSpeed;
        var push = _push;
        _push = _push.MoveToward(Vector2.Zero, _push.Length() * Mathf.Min(1, PushFade * seconds));
        return intent with { Velocity = intent.Velocity * speed * time + push };
    }

    // Made when first needed, which only the host does, and where it started.
    private StalkerMind Mind => _mind ??= new StalkerMind(
        Game.Of(this).LevelOverseer!, Game.Of(this).Paths!, startingSpot: _startingSpot, Random.Shared,
        Game.Of(this).StrikeTurns!);

    private void SoundLikeCircling(float seconds)
    {
        var volume = IsCircling
            ? _fullVolume
            : Mathf.MoveToward(_circlingSound.VolumeLinear, 0, _fullVolume * seconds / FadeSeconds);
        _circlingSound.VolumeLinear = volume;
        if (IsCircling && !_circlingSound.Playing)
        {
            _circlingSound.Play();
        }
        else if (volume == 0 && _circlingSound.Playing)
        {
            _circlingSound.Stop();
        }
    }

    private string NameOf(ICharacter raider)
    {
        if (raider != _noticed.Raider)
        {
            _noticed = (raider, ((Node)raider).Name.ToString());
        }

        return _noticed.Name;
    }

    // The checks that run the game read these words.
    private string Describe(StalkerMind mind) => mind.Activity switch
    {
        StalkerActivity.Staggered => "staggered",
        StalkerActivity.Retreating => "retreating",
        StalkerActivity.WindingUp => "winding up",
        StalkerActivity.Lunging => "lunging",
        StalkerActivity.Approaching => $"approaching {NameOf(mind.Noticed!)}",
        StalkerActivity.Circling => $"circling {NameOf(mind.Noticed!)}",
        StalkerActivity.Chasing => $"chasing {NameOf(mind.Noticed!)}",
        StalkerActivity.Searching => "Searching",
        _ => "wandering",
    };
}
