using Godot;
using Raidiance.Connecting;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The character of a player, as each computer in the Party has it: the body, the figure, the hands and at most one
/// Weapon. It also carries the messages between the player and the Host.
/// </summary>
/// <remarks>
/// <para><see cref="RaiderHost"/> decides what happens to the Raider. Only the computer of the Host has it.</para>
/// <para><see cref="OwnPlayer"/> has the input, the camera and the displays. Only the computer of the player has it.
/// </para>
/// <para>A Downed Raider lies on the floor and blocks nothing. They are a Usable, because another Raider can revive
/// them.</para>
/// </remarks>
public partial class Raider : CharacterBody2D, ICharacter, IUsable
{
    public const float TilesPerSecond = 7.5f;

    /// <summary>All Raiders in the Level, also those who are Downed.</summary>
    public static readonly Group<Raider> All = new("raiders");

    [Export] private RaiderFigure _figure = null!;
    [Export] private PackedScene _ownPlayerScene = null!;
    [Export] private PackedScene? _startingWeapon;

    // Only on the computer of its player.
    private OwnPlayer? _ownPlayer;
    // Only on the computer of the Host.
    private RaiderHost? _host;
    private bool _isDowned;
    private long _revivesPlayerId;
    private uint _layersWhileStanding;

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
    /// Its health as a share of full. Only the host and the player who owns it know it, so that no one sees
    /// another's health. For everyone else it is always full.
    /// </summary>
    public float HealthFraction => _host?.HealthFraction ?? _ownPlayer?.HealthFraction ?? 1;

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        Raider.All.Add(this);
        IUsable.All.Add(this);
        _layersWhileStanding = CollisionLayer;
        _figure.Prepare(GlobalPosition, Aim);
        TakeStartingWeaponIfAny();
        Hands.Changed += ShowPose;

        // Both only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (Multiplayer.IsServer())
        {
            _host = new RaiderHost(this);
        }

        if (PlayerId == Multiplayer.GetUniqueId())
        {
            // Players can always make out their own Raider, even in Darkness.
            _figure.Material = null;
            _ownPlayer = _ownPlayerScene.Instantiate<OwnPlayer>();
            _ownPlayer.Prepare(this);
            AddChild(_ownPlayer);
        }

        LieDownOrStand();
    }

    public override void _PhysicsProcess(double delta)
    {
        _ownPlayer?.HandleInputKeys();
        _host?.MoveAndAct((float)delta);
    }

    public override void _Process(double delta)
    {
        if (_ownPlayer is not null)
        {
            _ownPlayer.HandleAimInput();
            _figure.ShowAt(GlobalPosition, _ownPlayer.Aim);
        }
        else
        {
            _figure.GlideTo(GlobalPosition, Aim, (float)delta);
        }

        _figure.ShowMovement(Velocity, (float)delta);
        Hands.Tick((float)delta);
        _ownPlayer?.ShowFrame((float)delta);
        _ownPlayer?.HandleUseKeyInput();
        _ownPlayer?.HandleAttackKeyInput();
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

    /// <summary>An Enemy's Strike hit it, from where the Enemy stood.</summary>
    public void TakeStrikeOnHost(Vector2 from) => _host?.TakeStrikeIfPossible(from);

    /// <summary>The other Raider begins to revive this one.</summary>
    public void BeUsedByOnHost(Raider other) => other._host?.StartReviving(_host!);

    /// <summary>What it holds stays on the spot.</summary>
    public void LetGoIfHoldingOnHost() => _host?.LetGoIfHolding();

    // --- Messages ---

    public void AskHostToSteer(Vector2 move, float aim) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.SteerOnHost, move, aim);

    // Sent every physics tick, so a lost message is made up for by the next one.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = PartyConnection.InputChannel)]
    private void SteerOnHost(Vector2 move, float aim) =>
        _host?.SteerIfAllowed(Multiplayer.GetRemoteSenderId(), move, aim);

    /// <summary>The host is told which thing and what for, so that the use key does that and nothing else.</summary>
    public void AskHostToUse(Node thing, Usage usage) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.UseOnHost, thing.GetPath(), (int)usage);

    // The host's own press of the use key arrives here too, with the host's id as the sender.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void UseOnHost(NodePath thing, int usage) =>
        _host?.UseIfAllowed(Multiplayer.GetRemoteSenderId(), thing, (Usage)usage);

    public void AskHostToStopReviving() =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.StopRevivingOnHost);

    // Reliable like the press, so that the two arrive in the order in which the player did them.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void StopRevivingOnHost() => _host?.StopRevivingIfAllowed(Multiplayer.GetRemoteSenderId());

    /// <summary>The attack has already started on the computer of its player, who does not wait for an answer.</summary>
    /// <param name="variant">The number from <see cref="Weapon.AttackStarted"/>.</param>
    public void AskHostToPassOnAttack(int variant) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.PassOnAttackOnHost, variant);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void PassOnAttackOnHost(int variant) =>
        _host?.PassOnAttackIfAllowed(Multiplayer.GetRemoteSenderId(), variant);

    public void HostTellsToShowAttack(int variant) => Rpc(MethodName.ShowAttack, variant);

    // The player who attacks has seen it already.
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowAttack(int variant) => ShowAttackIfOfAnotherPlayer(variant);

    /// <summary>The attack has already touched it on the computer of its player.</summary>
    public void AskHostToPassOnContact(IAttackable enemy) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.PassOnContactOnHost, ((Node)enemy).GetPath());

    // On the same channel as the attack, so that it arrives after it.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void PassOnContactOnHost(NodePath enemy) =>
        _host?.PassOnContactIfAllowed(Multiplayer.GetRemoteSenderId(), enemy);

    public void HostTellsToShowContact(NodePath enemy) => Rpc(MethodName.ShowContact, enemy);

    // The player who attacks has seen it already.
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowContact(NodePath enemy) => ShowContactIfOfAnotherPlayer(enemy);

    /// <summary>Only its owner is told, because no one else may know its health.</summary>
    public void HostTellsToShowStrike(float healthFraction, Vector2 towards) =>
        RpcId(PlayerId, MethodName.ShowStrike, healthFraction, towards);

    // The host's own Raider is "sent" it too, which is why it is local as well.
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowStrike(float healthFraction, Vector2 towards) => _ownPlayer?.ShowStrike(healthFraction, towards);

    /// <summary>Only its owner is told, like a Strike.</summary>
    public void HostTellsToShowRevive(float healthFraction) =>
        RpcId(PlayerId, MethodName.ShowRevive, healthFraction);

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowRevive(float healthFraction) => _ownPlayer?.ShowRevive(healthFraction);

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
        Weapon.AttackStarted += AskHostToPassOnAttack;
        Weapon.AttackStarted += ShowAttackOnFigureIfAllowed;
        Weapon.EnemyTouched += AskHostToPassOnContact;
        Weapon.EnemyTouched += ShowContactOnFigure;
        Weapon.AttackEnded += _figure.EndSwingIfAny;
        _figure.PutInHands(Weapon);
    }

    private void ShowAttackIfOfAnotherPlayer(int variant)
    {
        if (_ownPlayer is null)
        {
            Weapon?.ShowAttack(variant);
            ShowAttackOnFigureIfAllowed(variant);
        }
    }

    private void ShowAttackOnFigureIfAllowed(int variant)
    {
        // The message can come late, and would make a Downed Raider stand.
        if (CanAttack)
        {
            _figure.ShowSwing((SwingSide)variant);
        }
    }

    private void ShowContactOnFigure(IAttackable enemy) => _figure.StopSwing();

    private void ShowContactIfOfAnotherPlayer(NodePath path)
    {
        if (_ownPlayer is null && IAttackable.Find(this, path) is { } enemy)
        {
            Weapon?.ShowContact(enemy);
            ShowContactOnFigure(enemy);
        }
    }

    /// <summary>Only a standing Raider blocks movement.</summary>
    private void LieDownOrStand()
    {
        CollisionLayer = IsDowned ? 0 : _layersWhileStanding;
        ShowPose();
        _ownPlayer?.ShowDowned(IsDowned);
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
