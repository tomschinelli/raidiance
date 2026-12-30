using System;
using Godot;
using Raidiance.Prototype;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The character of a player, as each computer in the Party has it: the body, the figure, the hands and at most one
/// Weapon.
/// </summary>
/// <remarks>
/// <para>It does what it is told, and does not know who tells it. On the computer of its player, that is a
/// <see cref="RaiderPlayerController"/>. On each other computer, it is a <see cref="RaiderRemoteController"/>.</para>
/// <para><see cref="RaiderHost"/> decides what happens to the Raider. Only the computer of the Host has it.</para>
/// <para><see cref="RaiderNetworkGateway"/> carries the messages between the player and the Host.</para>
/// <para>A Downed Raider lies on the floor and blocks nothing. They are a Usable, because another Raider can revive
/// them.</para>
/// </remarks>
public partial class Raider : CharacterBody2D, ICharacter, IUsable
{
    public const float TilesPerSecond = 7.5f;

    /// <summary>All Raiders in the Level, also those who are Downed.</summary>
    public static readonly Group<Raider> All = new("raiders");

    [Export] private RaiderFigure _figure = null!;
    [Export] private PackedScene? _startingWeapon;
    // PROTOTYPE
    [Export] private RaiderLamps _lamps = null!;

    /// <summary>It got Downed, or stood up again.</summary>
    public event Action? DownedChanged;

    private bool _isDowned;
    private long _revivesPlayerId;
    private uint _layersWhileStanding;

    // --- Copied by the Synchronizer ---
    // The node in raider.tscn sends these from the Host to everyone, all the time, together with Position and Velocity.

    /// <summary>The direction it faces according to the host, in radians.</summary>
    [Export] public float Aim { get; set; }

    /// <summary>Whether it is Downed according to the host, who tells everyone, those who join late included.</summary>
    [Export]
    public bool IsDowned
    {
        get => _isDowned;
        set
        {
            var hasChanged = value != _isDowned;
            _isDowned = value;
            // Whoever joins late is told before the Raider is ready.
            if (hasChanged && IsNodeReady())
            {
                LieDownOrStand();
                DownedChanged?.Invoke();
            }
        }
    }

    /// <summary>
    /// The player whose Raider it revives according to the host, or 0. The host tells everyone, because all can see it
    /// at work.
    /// </summary>
    [Export]
    public long RevivesPlayerId
    {
        get => _revivesPlayerId;
        set
        {
            var hasChanged = value != _revivesPlayerId;
            _revivesPlayerId = value;
            if (hasChanged && IsNodeReady())
            {
                ShowPose();
            }
        }
    }

    /// <summary>How far it is with that according to the host, from 0 to 1.</summary>
    [Export] public float ReviveProgress { get; set; }

    // PROTOTYPE, down to CrosshairDistance.

    /// <summary>What shines at it according to the Host.</summary>
    [Export] public Shining Shining { get; set; }

    /// <summary>As in <see cref="LampWish"/>, and so are the two after it.</summary>
    [Export] public int Mode { get; set; }

    [Export] public float Shake { get; set; }

    [Export] public float CrosshairDistance { get; set; }

    // --- Not copied ---

    /// <summary>PROTOTYPE.</summary>
    public RaiderLamps Lamps => _lamps;

    /// <summary>The messages about it, for its controller to send and to listen to.</summary>
    [Export] public RaiderNetworkGateway Network { get; private set; } = null!;

    /// <summary>The player whose Raider it is.</summary>
    public long PlayerId { get; private set; }

    public Vector2 Centre => GlobalPosition;

    public float FieldOfViewInDegrees => 360;

    public bool IsLightAverse => false;

    public Usage? Offers => IsDowned ? Usage.Revive : null;

    /// <summary>What it holds, which everyone knows.</summary>
    public Hands Hands { get; } = new();

    /// <summary>What it attacks with, which every computer has.</summary>
    public Weapon? Weapon { get; private set; }

    /// <summary>Not with Full Hands, while Reviving or while Downed, which every computer knows.</summary>
    public bool CanAttack => Pose is RaiderPose.FreeHands;

    /// <summary>Where this computer draws it, which can be a little off from where the host has it.</summary>
    public Vector2 ShownPosition => _figure.ShownPosition;

    /// <summary>Which way this computer draws it facing, in radians.</summary>
    public float ShownAim => _figure.ShownAim;

    /// <summary>
    /// Its health as this computer shows it. The host tells only the player who owns it, so that no one sees another's
    /// health. For everyone else it is always full.
    /// </summary>
    public RaiderHealth ShownHealth { get; } = new();

    /// <summary>Its health as a share of full: the correct one on the host, and the shown one for everyone else.</summary>
    public float HealthFraction => Network.Host?.HealthFraction ?? ShownHealth.Fraction;

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        Raider.All.Add(this);
        IUsable.All.Add(this);
        _layersWhileStanding = CollisionLayer;
        _figure.Prepare(GlobalPosition, Aim);
        TakeStartingWeaponIfAny();
        Hands.Changed += ShowPose;
        LieDownOrStand();
    }

    // RaiderSpawner makes the controller run before both of these.
    public override void _PhysicsProcess(double delta) => Network.Host?.MoveAndAct((float)delta);

    public override void _Process(double delta)
    {
        Hands.Tick((float)delta);
        ShownHealth.Tick((float)delta);
    }

    // The same for everyone, because messages find their Raider by its path.
    public static string NameFor(long playerId) => playerId.ToString();

    /// <summary>To be called before it enters the tree.</summary>
    public void Prepare(long playerId, Vector2 position)
    {
        PlayerId = playerId;
        Name = NameFor(playerId);
        Position = position;
    }

    /// <summary>For each frame: shows it where the host has it, but with this aim at once.</summary>
    public void ShowAimingAtOnce(float aim, float seconds)
    {
        _figure.ShowAt(GlobalPosition, aim);
        _figure.ShowMovement(Velocity, seconds);
    }

    /// <summary>For each frame: shows it closer to where the host has it and to where it aims there.</summary>
    public void ShowGliding(float seconds)
    {
        _figure.GlideTo(GlobalPosition, Aim, seconds);
        _figure.ShowMovement(Velocity, seconds);
    }

    /// <summary>
    /// PROTOTYPE. For each frame, once the figure is in its place: shows its Lights as its player wants them right now.
    /// </summary>
    public void ShowLampsAtOnce(LampWish wish)
    {
        var banelamp = Banelamp.HeldBy(this)?.Kind;
        var shining = wish.WhatShines(CanAttack, banelamp is not null);
        _lamps.Show(new LampState(shining, banelamp, wish.Mode, wish.Shake, wish.CrosshairDistance));
    }

    /// <summary>PROTOTYPE. The same, as the Host tells it.</summary>
    public void ShowLampsFromHost() =>
        _lamps.Show(new LampState(Shining, Banelamp.HeldBy(this)?.Kind, Mode, Shake, CrosshairDistance));

    /// <summary>From now on, one can make it out even in Darkness.</summary>
    public void StayVisibleInDarkness() => _figure.Material = null;

    /// <summary>It attacks, whoever's Raider it is.</summary>
    /// <param name="variant">The number from <see cref="Weapon.AttackStarted"/>.</param>
    public void ShowAttack(int variant) => Weapon?.ShowAttack(variant);

    /// <summary>Its attack touched this Enemy, whoever's Raider it is.</summary>
    public void ShowContact(IAttackable enemy) => Weapon?.ShowContact(enemy);

    /// <summary>An Enemy's Strike hit it, from where the Enemy stood.</summary>
    public void TakeStrikeOnHost(Vector2 from) => Network.Host?.TakeStrikeIfPossible(from);

    /// <summary>The other Raider begins to revive this one.</summary>
    public void BeUsedByOnHost(Raider other) => other.Network.Host?.StartReviving(Network.Host!);

    /// <summary>What it holds stays on the spot.</summary>
    public void LetGoIfHoldingOnHost()
    {
        Network.Host?.LetGoIfHolding();
        // PROTOTYPE
        Banelamp.HeldBy(this)?.LieDownOnHost(GlobalPosition);
    }

    // --- Helpers ---

    // Every computer makes its own. Messages find it by its path, so the name is the same for every kind.
    private void TakeStartingWeaponIfAny()
    {
        if (_startingWeapon is null)
        {
            return;
        }

        Weapon = _startingWeapon.Instantiate<Weapon>();
        Weapon.Name = "Weapon";
        Weapon.Prepare(this, GetRid());
        _figure.PutInHands(Weapon);
    }

    /// <summary>Only a standing Raider blocks movement.</summary>
    private void LieDownOrStand()
    {
        CollisionLayer = IsDowned ? 0 : _layersWhileStanding;
        ShowPose();
    }

    private RaiderPose Pose => this switch
    {
        { IsDowned: true } => RaiderPose.Downed,
        { RevivesPlayerId: not 0 } => RaiderPose.Reviving,
        { Hands.AreFull: true } => RaiderPose.Carrying,
        _ => RaiderPose.FreeHands,
    };

    private void ShowPose()
    {
        _figure.ShowPose(Pose);
        // Only now that the figure has hidden the Weapon, so that nothing of the attack shows.
        if (!CanAttack)
        {
            Weapon?.EndAttackIfAny();
        }
    }
}
