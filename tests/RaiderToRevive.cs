using Godot;
using Raidiance.Sight;

namespace Raidiance.Tests;

public sealed class RaiderToRevive : ICharacter
{
    public Vector2 Centre => Vector2.Zero;

    public float Aim => 0;

    public float FieldOfViewInDegrees => 360;

    public bool IsLightAverse => false;

    public bool IsDowned { get; set; } = true;
}
