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
/// <para>The Host decides who gets it and tells all players. <see cref="Raiders.Hands"/> tells what the carrier can do.
/// </para>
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

    private Raider? _carrier;

    /// <summary>For the rules it is where the host has the carrier, not where a computer draws them.</summary>
    public override Vector2 Centre => _carrier?.Centre ?? base.Centre;

    public override Usage? Offers => _carrier is null ? Usage.Carry : null;

    public Usage OffersItsHolder => Usage.PutDown;

    public override void _Ready()
    {
        base._Ready();
        ProcessPriority = AfterTheRaiders;
        SetProcess(false);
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
        if (_carrier is not null)
        {
            GlobalPosition = _carrier.ShownPosition;
            _picture.Position = Vector2.FromAngle(_carrier.ShownAim) * InHandsInPixels;
        }
    }

    public override void BeUsedBy(Raider raider) => Rpc(MethodName.PickUp, raider.GetPath());

    public void BeLetGo() => Rpc(MethodName.PutDown, Centre);

    protected override void TellLateJoiner(long playerId)
    {
        if (!Multiplayer.IsServer())
        {
            return;
        }

        if (_carrier is null)
        {
            RpcId(playerId, MethodName.PutDown, Centre);
        }
        else
        {
            RpcId(playerId, MethodName.PickUp, _carrier.GetPath());
        }
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PickUp(NodePath carrier)
    {
        _carrier = GetNode<Raider>(carrier);
        _carrier.Hands.Take(this);
        _picture.ZIndex = AboveTheCarrier;
        SetProcess(true);
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PutDown(Vector2 at)
    {
        _carrier?.Hands.Empty();
        _carrier = null;
        GlobalPosition = at;
        _picture.Position = Vector2.Zero;
        _picture.ZIndex = 0;
        SetProcess(false);
    }
}
