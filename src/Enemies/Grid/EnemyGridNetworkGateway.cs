using System;
using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// Carries the messages about the grid of one Enemy from the Host to the other computers. It only passes them on and
/// decides nothing.
/// </summary>
/// <remarks>
/// <para>Every computer has one for each grid, because Godot delivers a message only to the same node on the other
/// computer. What arrives is an event.</para>
/// <para>Nothing arrives on the computer of the Host, because the Host has already changed its own
/// <see cref="EnemyGrid"/>.</para>
/// </remarks>
public partial class EnemyGridNetworkGateway : Node
{
    /// <summary>The grid of the Host changed. It brings all cells, from <see cref="EnemyGrid.ToBytes"/>.</summary>
    public event Action<byte[]>? ChangeArrived;

    /// <summary>
    /// Only for a player who joins later: the grid as it is now. It brings all cells, from
    /// <see cref="EnemyGrid.ToBytes"/>.
    /// </summary>
    public event Action<byte[]>? GridForLateJoinerArrived;

    // --- Messages ---

    public void HostTellsToChangeGrid(byte[] cells) => Rpc(MethodName.ChangeGrid, cells);

    // Not on the Host, which has already changed its own grid.
    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ChangeGrid(byte[] cells) => ChangeArrived?.Invoke(cells);

    /// <summary>Apart from a change, because nothing happens to the grid at this moment.</summary>
    public void HostTellsLateJoinerTheGrid(byte[] cells, long playerId) =>
        RpcId(playerId, MethodName.StartWithGrid, cells);

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StartWithGrid(byte[] cells) => GridForLateJoinerArrived?.Invoke(cells);
}
