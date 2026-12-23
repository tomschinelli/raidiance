using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>
/// Tells the rules what is in the Level at this moment: the Light Sources, the walls and the other obstacles.
/// </summary>
/// <remarks>
/// It is the connection between the rules and Godot. It gets the data from the physics bodies of Godot, and these agree
/// with the Shadows on the screen. The rules know only <see cref="Sight.ISurroundings"/>. Thus, the tests can use a
/// simple replacement.
/// </remarks>
public sealed class LevelSurroundings : ISurroundings
{
    // Larger than any Level, and more than any has in it.
    private const float EverywhereInTiles = 10_000;
    private const int MostShapes = 4096;

    private static readonly Variant BodyKey = "rid";
    private static readonly Variant ShapeKey = "shape";

    private readonly Node _anyInLevel;
    private readonly RayCast2D _lightRay = RayStoppedBy(PhysicsLayers.CastsShadow);
    private readonly RayCast2D _sightRay = RayStoppedBy(PhysicsLayers.BlocksLineOfSight);

    public LevelSurroundings(Node anyInLevel)
    {
        _anyInLevel = anyInLevel;
        anyInLevel.AddChild(_lightRay);
        anyInLevel.AddChild(_sightRay);
    }

    public IEnumerable<ILightSource> LightSources => Groups.LightSources.Members(_anyInLevel.GetTree());

    public bool IsLightBlocked(Vector2 from, Vector2 to) =>
        IsAnyBetween(from, to, _lightRay);

    public bool IsLineOfSightBlocked(Vector2 from, Vector2 to) =>
        IsAnyBetween(from, to, _sightRay);

    // Read from the physics, so that whatever blocks counts without having to register anywhere. Enemies ask for them
    // many times a second, so everything that Godot hands over is freed at once instead of left to the garbage collector.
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
            using var found = (Godot.Collections.Array)Space.IntersectShape(query, MostShapes);
            return
            [
                .. found.Select(BodyAndShapeIn)
                    .OrderBy(found => found.Body.Id)
                    .ThenBy(found => found.Shape)
                    .Select(found => ObstacleFor(found.Body, found.Shape)),
            ];
        }
    }

    private PhysicsDirectSpaceState2D Space => _anyInLevel.GetViewport().FindWorld2D().DirectSpaceState;

    private static (Rid Body, int Shape) BodyAndShapeIn(Variant found)
    {
        using (found)
        {
            using var fields = found.AsGodotDictionary();
            return (fields[BodyKey].AsRid(), fields[ShapeKey].AsInt32());
        }
    }

    private static Obstacle ObstacleFor(Rid body, int number)
    {
        using var transform = PhysicsServer2D.BodyGetState(body, PhysicsServer2D.BodyState.Transform);
        var place = transform.AsTransform2D() * PhysicsServer2D.BodyGetShapeTransform(body, number);
        var shape = PhysicsServer2D.BodyGetShape(body, number);
        using var data = PhysicsServer2D.ShapeGetData(shape);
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

    // Kept and asked again, because each ray sent through the physics directly leaves objects with finalizers behind,
    // even if disposed. Enemies ask so often that those made the garbage collector stop the game for several frames.
    private static RayCast2D RayStoppedBy(PhysicsLayers layer) => new() { Enabled = false, CollisionMask = (uint)layer };

    // Godot leaves out the shape a ray starts in, so a Light Source casts no Shadow from its own Light.
    private static bool IsAnyBetween(Vector2 from, Vector2 to, RayCast2D ray)
    {
        ray.GlobalPosition = from;
        ray.TargetPosition = to - from;
        ray.ForceRaycastUpdate();
        return ray.IsColliding();
    }
}
