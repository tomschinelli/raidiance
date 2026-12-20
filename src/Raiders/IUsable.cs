using Godot;

namespace Raidiance.Raiders;

/// <summary>Something a Raider can use with E when it is in range.</summary>
public interface IUsable
{
    Vector2 Centre { get; }

    /// <summary>What E would do to it right now, or nothing.</summary>
    Usage? Offers { get; }

    /// <summary>For the host only, once it has chosen this.</summary>
    void Use();
}
