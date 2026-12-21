using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>Reads from the Level as it is being played, whose physics bodies match what casts Shadow on screen.</summary>
public sealed class LevelSurroundings(Node anyInLevel) : ISurroundings
{
    // Larger than any Level, and more than any has in it.
    private const float EverywhereInTiles = 10_000;
    private const int MostShapes = 4096;

    public IEnumerable<ILightSource> LightSources =>
        anyInLevel.GetTree().GetNodesInGroup(Groups.LightSources).Cast<ILightSource>();

    public bool IsLightBlocked(Vector2 from, Vector2 to) =>
        IsAnyBetween(from, to, PhysicsLayers.CastsShadow);

    public bool IsLineOfSightBlocked(Vector2 from, Vector2 to) =>
        IsAnyBetween(from, to, PhysicsLayers.BlocksLineOfSight);

    // Read from the physics, so that whatever blocks counts without having to register anywhere.
    public IReadOnlyList<Obstacle> Obstacles
    {
        get
        {
            using var everywhere = new RectangleShape2D { Size = Vector2.One * Tiles.ToPixels(EverywhereInTiles) };
            using var query = new PhysicsShapeQueryParameters2D
            {
                Shape = everywhere,
                CollisionMask = (uint)(PhysicsLayers.Walls | PhysicsLayers.CastsShadow),
            };
            return
            [
                .. Space.IntersectShape(query, MostShapes)
                    .Select(found => (Body: found["rid"].AsRid(), Shape: found["shape"].AsInt32()))
                    .OrderBy(found => found.Body.Id)
                    .ThenBy(found => found.Shape)
                    .Select(found => ObstacleFor(found.Body, found.Shape)),
            ];
        }
    }

    private PhysicsDirectSpaceState2D Space => anyInLevel.GetViewport().FindWorld2D().DirectSpaceState;

    private static Obstacle ObstacleFor(Rid body, int number)
    {
        var place = PhysicsServer2D.BodyGetState(body, PhysicsServer2D.BodyState.Transform).AsTransform2D()
            * PhysicsServer2D.BodyGetShapeTransform(body, number);
        var shape = PhysicsServer2D.BodyGetShape(body, number);
        var data = PhysicsServer2D.ShapeGetData(shape);
        var (corners, radius) = PhysicsServer2D.ShapeGetType(shape) switch
        {
            PhysicsServer2D.ShapeType.Circle => (new[] { Vector2.Zero }, data.AsSingle()),
            PhysicsServer2D.ShapeType.Rectangle => (CornersOf(halfSize: data.AsVector2()), 0),
            PhysicsServer2D.ShapeType.ConvexPolygon => (data.AsVector2Array(), 0),
            var other => throw new NotSupportedException($"Enemies cannot find a path around a {other} yet"),
        };
        var layers = (PhysicsLayers)PhysicsServer2D.BodyGetCollisionLayer(body);
        return new Obstacle([.. corners.Select(corner => place * corner)], radius,
            isInTheWay: layers.HasFlag(PhysicsLayers.Walls), castsShadow: layers.HasFlag(PhysicsLayers.CastsShadow));
    }

    private static Vector2[] CornersOf(Vector2 halfSize) =>
        [-halfSize, new(halfSize.X, -halfSize.Y), halfSize, new(-halfSize.X, halfSize.Y)];

    // Godot leaves out the shape a ray starts in, so a Light Source casts no Shadow from its own Light.
    private bool IsAnyBetween(Vector2 from, Vector2 to, PhysicsLayers layer)
    {
        using var ray = PhysicsRayQueryParameters2D.Create(from, to, (uint)layer);
        return Space.IntersectRay(ray).Count > 0;
    }
}
