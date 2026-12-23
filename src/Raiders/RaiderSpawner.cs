using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>
/// Makes a Raider for each player in the Party, and removes it when the player disconnects. What the
/// Raider holds stays in the Level. A player who comes after the Raid has a <see cref="RaidResult"/> gets no Raider.
/// </summary>
/// <remarks>
/// It also finds a free spot near the start and a color for the new <see cref="Raider"/>. Only the Host does this.
/// Godot then makes the same Raider on the other computers.
/// </remarks>
public partial class RaiderSpawner : MultiplayerSpawner
{
    private const float SpotSpacingInTiles = 1.25f;
    private const float SpotRadiusInTiles = 0.5f;
    private const int RingsOfSpots = 5;

    [Export] private PackedScene _raiderScene = null!;
    [Export] private Node2D _start = null!;

    public override void _Ready()
    {
        SpawnFunction = Callable.From<Godot.Collections.Array, Node>(CreateRaider);
    }

    /// <summary>For the host only: everyone else is sent the Raiders.</summary>
    public void SpawnParty()
    {
        SpawnRaider(Multiplayer.GetUniqueId());
        foreach (var playerId in Multiplayer.GetPeers())
        {
            SpawnRaider(playerId);
        }

        // Only a Raid started with the launch options lets others in later. PartyConnection makes sure of that.
        Multiplayer.PeerConnected += SpawnRaider;
        Multiplayer.PeerDisconnected += RemoveRaiderLater;
        TreeExiting += () =>
        {
            Multiplayer.PeerConnected -= SpawnRaider;
            Multiplayer.PeerDisconnected -= RemoveRaiderLater;
        };
    }

    private void SpawnRaider(long playerId)
    {
        // The Host allowed them to join just before the Raid got its result. PartyConnection sends them away again.
        if (Game.Of(this).IsDecided)
        {
            return;
        }

        Spawn(new Godot.Collections.Array { playerId, FindFreeSpot(), FindFreeColour() });
    }

    // Later in this frame. Someone else may have gone in the same moment, and until Godot has told about everyone, it
    // logs an error for a message to all, such as where something held was let go.
    private void RemoveRaiderLater(long playerId) => CallDeferred(MethodName.RemoveRaider, playerId);

    private void RemoveRaider(long playerId)
    {
        // The Raid may have ended in the same frame.
        if (!IsInsideTree())
        {
            return;
        }

        // Whoever came too late for this Raid never had a Raider.
        if (GetNode(SpawnPath).GetNodeOrNull<Raider>(Raider.NameFor(playerId)) is not { } raider)
        {
            return;
        }

        // While everyone still has the Raider, so that what they held stays where they were.
        raider.Hands.LetGo();
        raider.QueueFree();
    }

    private Node CreateRaider(Godot.Collections.Array playerIdPositionAndColour)
    {
        var raider = _raiderScene.Instantiate<Raider>();
        raider.Prepare(playerIdPositionAndColour[0].AsInt64(), playerIdPositionAndColour[1].AsVector2(),
            playerIdPositionAndColour[2].AsInt32());
        return raider;
    }

    private int FindFreeColour() => RaiderColours.LeastWorn(
        [.. GetNode(SpawnPath).GetChildren().Cast<Raider>().Select(raider => raider.ColourNumber)]);

    private Vector2 FindFreeSpot() =>
        SpotsAroundStart().Where(IsFree).DefaultIfEmpty(_start.GlobalPosition).First();

    private IEnumerable<Vector2> SpotsAroundStart() =>
        from ring in Enumerable.Range(0, RingsOfSpots + 1)
        from x in Enumerable.Range(-ring, 2 * ring + 1)
        from y in Enumerable.Range(-ring, 2 * ring + 1)
        where Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == ring
        select _start.GlobalPosition + new Vector2(x, y) * Tiles.ToPixels(SpotSpacingInTiles);

    private bool IsFree(Vector2 spot)
    {
        // Freed at once, or a shape still waiting for the garbage collector is reported as leaked at exit.
        using var circle = new CircleShape2D { Radius = Tiles.ToPixels(SpotRadiusInTiles) };
        using var raiderSized = new PhysicsShapeQueryParameters2D
        {
            Shape = circle,
            Transform = new Transform2D(0, spot),
            CollisionMask = (uint)(PhysicsLayers.Walls | PhysicsLayers.Raiders | PhysicsLayers.Enemies),
        };
        return _start.GetWorld2D().DirectSpaceState.IntersectShape(raiderSized, maxResults: 1).Count == 0;
    }
}
