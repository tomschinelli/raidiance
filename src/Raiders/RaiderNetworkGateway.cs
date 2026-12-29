using System;
using Godot;
using Raidiance.Connecting;
using Raidiance.Prototype;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// Carries the messages about one <see cref="Raider"/> from computer to computer: what their player wants goes to the
/// Host, and what the Host decided comes back. It only passes them on and decides nothing.
/// </summary>
/// <remarks>
/// <para>Every computer has one for each Raider, because Godot delivers a message only to the same node on the other
/// computer.</para>
/// <para>On the computer of the Host, it gives the messages to <see cref="RaiderHost"/>. For a player, a message that
/// arrives is an event.</para>
/// <para>What is true all the time, such as the position, does not come this way. The Synchronizer copies it.</para>
/// </remarks>
public partial class RaiderNetworkGateway : Node
{
    [Export] private Raider _raider = null!;

    /// <summary>
    /// The Raider attacks. The number is the one from <see cref="Weapon.AttackStarted"/>. This also arrives at the player
    /// who attacks, but only <see cref="RaiderRemoteController"/> listens, because that player has seen the attack
    /// already.
    /// </summary>
    public event Action<int>? AttackArrived;

    /// <summary>
    /// The attack of the Raider touched the Enemy at this path. As for the attack, only
    /// <see cref="RaiderRemoteController"/> listens.
    /// </summary>
    public event Action<NodePath>? ContactArrived;

    /// <summary>
    /// Only on the computer of the player whose Raider it is: a Strike hit the Raider. It brings the Health that is left,
    /// as a share of full, and the direction to where the Strike came from.
    /// </summary>
    public event Action<float, Vector2>? StrikeArrived;

    /// <summary>
    /// Only on the computer of the player whose Raider it is: someone revived the Raider. It brings their Health, as a
    /// share of full.
    /// </summary>
    public event Action<float>? ReviveArrived;

    /// <summary>Only on the computer of the Host. It has the rules, for the Raider to call.</summary>
    public RaiderHost? Host { get; private set; }

    public override void _Ready()
    {
        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (Multiplayer.IsServer())
        {
            Host = new RaiderHost(_raider, this);
        }
    }

    // --- Messages ---

    public void AskHostToSteer(Vector2 move, float aim) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.SteerOnHost, move, aim);

    // Sent every physics tick, so a lost message is made up for by the next one.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = PartyConnection.InputChannel)]
    private void SteerOnHost(Vector2 move, float aim) =>
        Host?.SteerIfAllowed(Multiplayer.GetRemoteSenderId(), move, aim);

    /// <summary>PROTOTYPE. The Host is told what the player wants to do with their Lantern and their Banelamp.</summary>
    public void AskHostToUseLamps(LampWish wish) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.UseLampsOnHost,
            wish.LanternIsOn, wish.WantsFocus, wish.WantsBanelight, wish.Mode, wish.Shake, wish.CrosshairDistance);

    // Sent every physics tick, as for steering.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = PartyConnection.InputChannel)]
    private void UseLampsOnHost(
        bool lanternIsOn, bool wantsFocus, bool wantsBanelight, int mode, float shake, float crosshairDistance) =>
        Host?.UseLampsIfAllowed(Multiplayer.GetRemoteSenderId(),
            new LampWish(lanternIsOn, wantsFocus, wantsBanelight, mode, shake, crosshairDistance));

    /// <summary>The host is told which thing and what for, so that the use key does that and nothing else.</summary>
    public void AskHostToUse(Node thing, Usage usage) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.UseOnHost, thing.GetPath(), (int)usage);

    // The host's own press of the use key arrives here too, with the host's id as the sender.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void UseOnHost(NodePath thing, int usage) =>
        Host?.UseIfAllowed(Multiplayer.GetRemoteSenderId(), thing, (Usage)usage);

    public void AskHostToStopReviving() =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.StopRevivingOnHost);

    // Reliable like the press, so that the two arrive in the order in which the player did them.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void StopRevivingOnHost() => Host?.StopRevivingIfAllowed(Multiplayer.GetRemoteSenderId());

    /// <summary>The attack has already started on the computer of its player, who does not wait for an answer.</summary>
    /// <param name="variant">The number from <see cref="Weapon.AttackStarted"/>.</param>
    public void AskHostToPassOnAttack(int variant) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.PassOnAttackOnHost, variant);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void PassOnAttackOnHost(int variant) =>
        Host?.PassOnAttackIfAllowed(Multiplayer.GetRemoteSenderId(), variant);

    public void HostTellsToShowAttack(int variant) => Rpc(MethodName.ShowAttack, variant);

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowAttack(int variant) => AttackArrived?.Invoke(variant);

    /// <summary>The attack has already touched it on the computer of its player.</summary>
    public void AskHostToPassOnContact(IAttackable enemy) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.PassOnContactOnHost, ((Node)enemy).GetPath());

    // On the same channel as the attack, so that it arrives after it.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void PassOnContactOnHost(NodePath enemy) =>
        Host?.PassOnContactIfAllowed(Multiplayer.GetRemoteSenderId(), enemy);

    public void HostTellsToShowContact(NodePath enemy) => Rpc(MethodName.ShowContact, enemy);

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowContact(NodePath enemy) => ContactArrived?.Invoke(enemy);

    /// <summary>Only its owner is told, because no one else may know its health.</summary>
    public void HostTellsToShowStrike(float healthFraction, Vector2 towards) =>
        RpcId(_raider.PlayerId, MethodName.ShowStrike, healthFraction, towards);

    // The host's own Raider is "sent" it too, which is why it is local as well.
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowStrike(float healthFraction, Vector2 towards) =>
        StrikeArrived?.Invoke(healthFraction, towards);

    /// <summary>Only its owner is told, like a Strike.</summary>
    public void HostTellsToShowRevive(float healthFraction) =>
        RpcId(_raider.PlayerId, MethodName.ShowRevive, healthFraction);

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowRevive(float healthFraction) => ReviveArrived?.Invoke(healthFraction);
}
