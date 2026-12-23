using Godot;
using Raidiance.Shared;

namespace Raidiance.Sight;

/// <summary>
/// What the rules for Light and sight know about a character: its position, its direction, its field of view, and if
/// Light hurts it. They also know if it is Downed.
/// </summary>
/// <remarks>
/// <see cref="Raiders.Raider"/> and <see cref="Enemies.Enemy"/> implement this interface. Thus, the same rules apply to
/// all characters.
/// </remarks>
public interface ICharacter
{
    /// <summary>All characters in the Level.</summary>
    public static readonly Group<ICharacter> All = new("characters");

    Vector2 Centre { get; }

    /// <summary>The direction it faces, in radians.</summary>
    float Aim { get; }

    /// <summary>How wide its Line of Sight is, with the aim in the middle; 360 is all the way round.</summary>
    float FieldOfViewInDegrees { get; }

    /// <summary>Whether Light hurts it, as it does Enemies and the Boss but never Raiders.</summary>
    bool IsLightAverse { get; }

    /// <summary>Whether it is a Downed Raider, whom Enemies ignore. No one else is ever Downed.</summary>
    bool IsDowned => false;
}
