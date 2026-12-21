namespace Raidiance.Levels;

/// <summary>
/// Changes a distance in tiles to a distance in pixels. The rules use tiles, but Godot uses pixels.
/// </summary>
public static class Tiles
{
    public const int PixelsPerTile = 32;

    public static float ToPixels(float tiles) => tiles * PixelsPerTile;
}
