using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// The part of the <see cref="RaiderSpawner"/> that is only on the computer of the Host. It makes a Raider for each
/// player in the Party, on a free spot near the start, and removes the Raider of a player who leaves.
/// </summary>
/// <remarks>
/// What the Raider holds stays in the Level. A player who comes after the Raid has a <see cref="RaidResult"/> gets no
/// Raider.
/// </remarks>
public sealed class RaiderSpawnerHost(RaiderSpawner spawner, Node2D start)
{
    private const float SpotSpacingInTiles = 1.25f;
    private const float SpotRadiusInTiles = 0.5f;
    private const int RingsOfSpots = 5;

    public void SpawnParty()
    {
        SpawnRaiderUnlessDecided(spawner.Multiplayer.GetUniqueId());
        foreach (var playerId in spawner.Multiplayer.GetPeers())
        {
            SpawnRaiderUnlessDecided(playerId);
        }
    }

    public void SpawnRaiderUnlessDecided(long playerId)
    {
        // The Host allowed them to join just before the Raid got its result. PartyConnection sends them away again.
        if (Game.Of(spawner).IsDecided)
        {
            return;
        }

        spawner.Spawn(new Godot.Collections.Array { playerId, FindFreeSpot() });
    }

    // Later in this frame. Someone else may have gone in the same moment, and until Godot has told about everyone, it
    // logs an error for a message to all, such as where something held was let go.
    public void RemoveRaiderLater(long playerId) =>
        Callable.From(() => RemoveRaiderIfThere(playerId)).CallDeferred();

    // --- Helpers ---

    private Vector2 FindFreeSpot() =>
        SpotsAroundStart().Where(IsFree).DefaultIfEmpty(start.GlobalPosition).First();

    private IEnumerable<Vector2> SpotsAroundStart() =>
        from ring in Enumerable.Range(0, RingsOfSpots + 1)
        from x in Enumerable.Range(-ring, 2 * ring + 1)
        from y in Enumerable.Range(-ring, 2 * ring + 1)
        where Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == ring
        select start.GlobalPosition + new Vector2(x, y) * Tiles.ToPixels(SpotSpacingInTiles);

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
        return start.GetWorld2D().DirectSpaceState.IntersectShape(raiderSized, maxResults: 1).Count == 0;
    }

    private void RemoveRaiderIfThere(long playerId)
    {
        // The Raid may have ended in the same frame.
        if (!GodotObject.IsInstanceValid(spawner) || !spawner.IsInsideTree())
        {
            return;
        }

        // Whoever came too late for this Raid never had a Raider.
        if (spawner.GetNode(spawner.SpawnPath).GetNodeOrNull<Raider>(Raider.NameFor(playerId)) is not { } raider)
        {
            return;
        }

        // While everyone still has the Raider, so that what they held stays where they were.
        raider.LetGoIfHoldingOnHost();
        raider.QueueFree();
    }
}
