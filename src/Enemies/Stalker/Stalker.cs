using System.Linq;
using Godot;
using Raidiance.Prototype;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Enemies;

/// <summary>
/// The Stalker in the Level, as each computer in the Party has it: its body, its sounds, its effects and the numbers that
/// a maker tunes. It also carries the messages from the Host to all players.
/// </summary>
/// <remarks>
/// <para><see cref="StalkerAiController"/> decides what the Stalker wants, and <see cref="StalkerHost"/> what happens to
/// it. Only the computer of the Host has them.</para>
/// <para>To tune all Stalkers, change the numbers in <c>stalker.tscn</c>. To tune one Stalker, change them where it
/// stands in the Level. <see cref="IStalkerNumbers"/> tells what each number does.</para>
/// <para>The sounds are important, because players cannot see a Stalker in Darkness. The sound is the only warning
/// there.</para>
/// <para>See <see cref="Enemy"/> for what all Enemies have.</para>
/// </remarks>
public partial class Stalker : Enemy, IHurtable, IStalkerNumbers
{
    public const float MaxHealth = 30;

    // Reaches from the edge of the largest Light to its middle, and farther than the noise of a Weapon.
    private const float HeardWithinInTiles = 20;

    // So that it does not break off with a click.
    private const float FadeSeconds = 0.3f;

    // Brief, so that it reads as a hit and not as another colour.
    private const float ShowHitSeconds = 0.12f;
    private const float DyingSeconds = 0.4f;

    private static readonly Color HitColour = new(3, 3, 3);

    // PROTOTYPE
    [Export] private Polygon2D _bodyPicture = null!;
    [Export] private Polygon2D _headPicture = null!;
    [Export] private Node2D _dummyBase = null!;
    [Export] private AudioStreamPlayer2D _circlingSound = null!;
    [Export] private AudioStreamPlayer2D _growlSound = null!;
    [Export] private AudioStreamPlayer2D _hitSound = null!;
    [Export] private AudioStreamPlayer2D _deathSound = null!;

    [ExportGroup("Movement")]
    [Export] public float TilesPerSecond { get; private set; } = Raider.TilesPerSecond * 0.85f;
    [Export] public float ChasingTilesPerSecond { get; private set; } = Raider.TilesPerSecond * 1.1f;

    [ExportGroup("Strike")]
    [Export] public float ShortestWaitSeconds { get; private set; } = 1;
    [Export] public float LongestWaitSeconds { get; private set; } = 3;
    [Export] public float WindUpSeconds { get; private set; } = 0.4f;
    [Export] public float ReachInTiles { get; private set; } = 6;
    [Export] public float LungeTilesPerSecond { get; private set; } = 25;
    [Export] public float LungePastThemInTiles { get; private set; } = 1.5f;

    [ExportGroup("Stagger")]
    [Export] public float StaggerSeconds { get; private set; } = 0.6f;

    [ExportGroup("Retreat")]
    [Export] public float RetreatSeconds { get; private set; } = 2;
    [Export] public float RetreatSecondsAfterStrike { get; private set; } = 0.25f;
    [Export] public float RetreatFurtherAwayInTiles { get; private set; } = 5;

    [ExportGroup("Search")]
    [Export] public float SearchSeconds { get; private set; } = 8;

    // Only on the computer of the Host.
    private StalkerHost? _host;
    private float _fullVolume;
    private bool _isGone;
    // PROTOTYPE
    private readonly WardView _wardView = new() { Name = "WardView" };
    private GripView _gripView = null!;

    /// <summary>
    /// What is left of its health according to the host, who tells everyone, those who join late included. It never
    /// goes up, and once it is gone the Stalker stays dead.
    /// </summary>
    [ExportGroup("Set by the Host")]
    [Export] public float HealthLeft { get; set; } = MaxHealth;

    /// <summary>Whether it circles a Raider according to the host, who tells everyone so that they hear it.</summary>
    [Export] public bool IsCircling { get; set; }

    /// <summary>PROTOTYPE. All of its <see cref="Ward"/> according to the Host, who tells everyone.</summary>
    [Export]
    public float[] WardNumbers
    {
        get => Ward.ToNumbers();
        set => Ward.TakeOver(value);
    }

    public bool IsDead => HealthLeft <= 0;

    /// <summary>PROTOTYPE. Which one it is and where it started. Everyone gets it when the Stalker appears.</summary>
    public EnemyPlace Place { get; private set; }

    /// <summary>PROTOTYPE. Its grid.</summary>
    public Ward Ward { get; private set; } = StalkerLooks.NewWardOf(StalkerLook.Dart);

    /// <summary>PROTOTYPE. What one hears of its Ward, and when its grid lights up.</summary>
    public WardOpeningView WardOpening { get; } = new() { Name = "WardOpening" };

    protected override StalkerHost? Host => _host;

    public override void _Ready()
    {
        base._Ready();
        _fullVolume = _circlingSound.VolumeLinear;
        _circlingSound.MaxDistance = Tiles.ToPixels(HeardWithinInTiles);
        _growlSound.MaxDistance = _hitSound.MaxDistance = _deathSound.MaxDistance = Tiles.ToPixels(HeardWithinInTiles);

        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (Multiplayer.IsServer())
        {
            var ward = new WardHost(this, Ward);
            _host = new StalkerHost(this, new StalkerAiController(this, ward), ward);
        }

        ShowLook();
        Figure.AddChild(_wardView);
        Figure.AddChild(WardOpening);
        _gripView = new GripView(_bodyPicture, _headPicture);
        Figure.AddChild(_gripView);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        _wardView.Show(Ward, IsDead, Game.Of(this).Options, (float)delta);
        WardOpening.Show(Ward, IsDead, Game.Of(this).Options, (float)delta);
        _gripView.Show(Ward, IsDead, Game.Of(this).Options, (float)delta);
        if (IsDead)
        {
            // Also for whoever joined after it died, who never saw it happen.
            Vanish();
            return;
        }

        SoundLikeCircling((float)delta);
    }

    public override void _ExitTree() => _host?.Leave();

    /// <summary>PROTOTYPE. To be called before it enters the tree.</summary>
    public void Prepare(EnemyPlace place)
    {
        Place = place;
        Position = place.At;
        Rotation = place.Facing;
        Ward = StalkerLooks.NewWardOf(place.Look);
    }

    /// <summary>PROTOTYPE. For the checks, which compare it between the players: each cell as this computer has it.</summary>
    public byte[] CellsOfWard() =>
    [
        .. from y in Enumerable.Range(0, Ward.GridSize)
           from x in Enumerable.Range(0, Ward.GridSize)
           let cell = new Vector2I(x, y)
           let filled = Ward.Patterns.Where(pattern => pattern.Has(cell)).Sum(pattern => 1 + 40 * pattern.FilledShareOf(cell))
           select (byte)((Ward.IsOpen(cell) ? 128 : 0) + (int)filled),
    ];

    /// <summary>The same as by steady Light. The checks use it, because Godot cannot pass them an <see cref="ICharacter"/>.</summary>
    public void Hurt(float amount) => Hurt(amount, attacker: null);

    /// <summary>For the host only.</summary>
    public void Hurt(float amount, ICharacter? attacker) => _host?.HurtIfPossible(amount, attacker);

    // --- Messages ---

    public void HostTellsToShowHit() => Rpc(MethodName.ShowHit);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowHit() => FlashAndSoundHit();

    /// <summary>The only warning of a Strike in Darkness, so everyone hears it at once and from where it is.</summary>
    public void HostTellsToGrowl() => Rpc(MethodName.Growl);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Growl() => _growlSound.Play();

    /// <summary>It wound up but does not lunge after all, so there is nothing left to warn of.</summary>
    public void HostTellsToStopGrowling() => Rpc(MethodName.StopGrowling);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StopGrowling() => _growlSound.Stop();

    public void HostTellsToDie() => Rpc(MethodName.Die);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Die() => VanishAndShowDeath();

    // --- Helpers ---

    /// <summary>PROTOTYPE.</summary>
    private void ShowLook()
    {
        (_bodyPicture.Polygon, _headPicture.Polygon) = StalkerLooks.OutlineOf(Place.Look);
        _bodyPicture.Color = StalkerLooks.ColourOf(Place.Look);
        _headPicture.Color = _bodyPicture.Color.Lightened(0.35f);
        _dummyBase.Visible = Place.IsDummy;
        // Only the picture is larger. With a larger body, a Stalker would get stuck in doors.
        Figure.Scale = Vector2.One * StalkerLooks.SizeOf(Place.Look);
        if (Place.IsDummy)
        {
            // Nobody walks through it, and it never moves.
            CollisionLayer |= (uint)PhysicsLayers.Walls;
        }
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
        IAttackable.All.Remove(this);
        SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, 0);
        SetPhysicsProcess(false);
        IsCircling = false;
        _circlingSound.Stop();
        _growlSound.Stop();
        // Someone who joined late never sees it die.
        Figure.Hide();
    }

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

    private void FlashAndSoundHit()
    {
        // It no longer means a lunge, which every attack that hurts it stops.
        _growlSound.Stop();
        _hitSound.Play();
        var tween = CreateTween();
        Figure.Modulate = HitColour;
        tween.TweenProperty(Figure, "modulate", Colors.White, ShowHitSeconds);
    }

    private void VanishAndShowDeath()
    {
        Vanish();
        // The news of its health may come first and have hidden it already, so it is shown again to die.
        Figure.Show();
        Figure.Modulate = Colors.White;
        _deathSound.Play();
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(Figure, "modulate:a", 0f, DyingSeconds);
        tween.TweenProperty(Figure, "scale", Figure.Scale * 1.6f, DyingSeconds);
        tween.Chain().TweenCallback(Callable.From(Figure.Hide));
    }
}
