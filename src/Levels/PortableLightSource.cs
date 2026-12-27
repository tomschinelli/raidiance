using Godot;
using Raidiance.Raiders;

namespace Raidiance.Levels;

/// <summary>
/// A Light Source that a Raider can carry through the Level and put down at their feet. It is always on, and its Light
/// is the same when a Raider carries it and when it is on the ground.
/// </summary>
/// <remarks>
/// <para>It blocks nothing and casts no Shadow, because its scene has no body. While a Raider carries it, its Light
/// comes from the center of the Raider. Thus, a wall in front of the Raider cannot block the Light.</para>
/// <para>The Host decides who gets it and tells all players, with <see cref="PortableLightSourceHost"/>.
/// <see cref="Raiders.Hands"/> tells what the carrier can do.</para>
/// </remarks>
[Tool]
public partial class PortableLightSource : LightSource, IHoldable
{
    // In front of the carrier, where the picture of the Raider has its hands.
    private const float InHandsInPixels = 13;
    // The picture of the carrier would hide it otherwise.
    private const int AboveTheCarrier = 1;
    // So that it follows where the carrier is drawn in this frame, not in the one before.
    private const int AfterTheRaiders = 1;

    [Export] private Node2D _picture = null!;

    // Only on the computer of the Host.
    private PortableLightSourceHost? _host;

    /// <summary>Who holds it, which everyone knows, or no one while it is on the ground.</summary>
    public Raider? Carrier { get; private set; }

    /// <summary>For the rules it is where the host has the carrier, not where a computer draws them.</summary>
    public override Vector2 Centre => Carrier?.Centre ?? base.Centre;

    public override Usage? Offers => Carrier is null ? Usage.Carry : null;

    public Usage OffersItsHolder => Usage.PutDown;

    public override void _Ready()
    {
        base._Ready();
        ProcessPriority = AfterTheRaiders;
        SetProcess(false);
        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (!Engine.IsEditorHint() && Multiplayer.IsServer())
        {
            _host = new PortableLightSourceHost(this);
            Multiplayer.PeerConnected += _host.TellLateJoiner;
        }
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (_host is not null)
        {
            Multiplayer.PeerConnected -= _host.TellLateJoiner;
        }
    }

    // It is always on and shines all round, so the editor does not offer to change that.
    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        var name = property["name"].AsStringName();
        if (name == LightSource.PropertyName.IsOn || name == LightSource.PropertyName.IsSwitchable
            || name == LightSource.PropertyName.WidthInDegrees)
        {
            property["usage"] = (int)PropertyUsageFlags.None;
        }
    }

    // Only while someone carries it.
    public override void _Process(double delta)
    {
        if (Carrier is not null)
        {
            GlobalPosition = Carrier.ShownPosition;
            _picture.Position = Vector2.FromAngle(Carrier.ShownAim) * InHandsInPixels;
        }
    }

    public override void BeUsedByOnHost(Raider raider) => _host?.PutInHandsOf(raider);

    public void BeLetGoOnHost() => _host?.PutOnGround();

    // --- Messages ---

    /// <summary>To everyone, or only to this player.</summary>
    public void HostTellsToMoveToHands(Raider carrier, long playerId = MultiplayerPeer.TargetPeerBroadcast) =>
        RpcId(playerId, MethodName.MoveToHands, carrier.GetPath());

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void MoveToHands(NodePath carrier) => GoIntoHandsOf(GetNode<Raider>(carrier));

    /// <summary>To everyone, or only to this player.</summary>
    public void HostTellsToMoveToGround(Vector2 at, long playerId = MultiplayerPeer.TargetPeerBroadcast) =>
        RpcId(playerId, MethodName.MoveToGround, at);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void MoveToGround(Vector2 at) => LieOnGround(at);

    // --- Helpers ---

    private void GoIntoHandsOf(Raider carrier)
    {
        Carrier = carrier;
        carrier.Hands.Take(this);
        _picture.ZIndex = AboveTheCarrier;
        SetProcess(true);
    }

    private void LieOnGround(Vector2 at)
    {
        Carrier?.Hands.Empty();
        Carrier = null;
        GlobalPosition = at;
        _picture.Position = Vector2.Zero;
        _picture.ZIndex = 0;
        SetProcess(false);
    }
}
