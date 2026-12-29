using Godot;
using Raidiance.Shared;

namespace Raidiance.Weapons;

/// <summary>
/// What a Weapon can touch: an Enemy or a practice dummy. It is a circle in the Level.
/// </summary>
/// <remarks>
/// A Raider does not implement it. Thus, no attack stops at a Raider or hurts one.
/// </remarks>
public interface IAttackable
{
    /// <summary>All in the Level that are alive.</summary>
    static readonly Group<IAttackable> All = new("attackables");

    /// <summary>
    /// The middle of it, where the player at this computer sees it. An attack goes by that, not by where the Host has
    /// it.
    /// </summary>
    Vector2 ShownPosition { get; }

    /// <summary>In pixels, from its middle to its edge.</summary>
    float BodyRadius { get; }

    /// <summary>
    /// For a path from another computer, which can lead to anything. Returns nothing if the Enemy is dead or gone.
    /// </summary>
    static IAttackable? Find(Node from, NodePath path) =>
        from.GetNodeOrNull(path) is IAttackable enemy and Node node && All.Has(node) ? enemy : null;
}
