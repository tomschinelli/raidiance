using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>Reads from the Level as it is being played, whose physics bodies match what casts Shadow on screen.</summary>
public sealed class LevelSurroundings(Node anyInLevel) : ISurroundings
{
    public IEnumerable<ILightSource> LightSources =>
        anyInLevel.GetTree().GetNodesInGroup(Groups.LightSources).Cast<ILightSource>();

    public bool IsLightBlocked(Vector2 from, Vector2 to) =>
        IsAnyBetween(from, to, PhysicsLayers.CastsShadow);

    public bool IsLineOfSightBlocked(Vector2 from, Vector2 to) =>
        IsAnyBetween(from, to, PhysicsLayers.BlocksLineOfSight);

    // Godot leaves out the shape a ray starts in, so a Light Source casts no Shadow from its own Light.
    private bool IsAnyBetween(Vector2 from, Vector2 to, PhysicsLayers layer)
    {
        using var ray = PhysicsRayQueryParameters2D.Create(from, to, (uint)layer);
        return anyInLevel.GetViewport().FindWorld2D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }
}
