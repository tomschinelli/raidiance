namespace Raidiance.Levels;

/// <summary>Distances in the rules are written in tiles; Godot wants them in pixels.</summary>
public static class Tiles
{
    public const int PixelsPerTile = 32;

    public static float ToPixels(float tiles) => tiles * PixelsPerTile;
}
