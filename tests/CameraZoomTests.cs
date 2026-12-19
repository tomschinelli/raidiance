using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class CameraZoomTests
{
    [Theory]
    [InlineData(1920, 1080, 2)]
    [InlineData(2560, 1440, 3)]
    [InlineData(3840, 2160, 4)]
    [InlineData(1152, 648, 1)]
    [InlineData(1600, 900, 2)]
    [InlineData(320, 180, 1)]
    [InlineData(3440, 1440, 3)]
    public void Each_art_pixel_covers_a_whole_number_of_screen_pixels(int width, int height, int zoom)
    {
        Assert.Equal(zoom, CameraZoom.For(new Vector2I(width, height)));
    }
}
