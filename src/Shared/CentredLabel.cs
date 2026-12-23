using Godot;

namespace Raidiance.Shared;

/// <summary>
/// Makes words that a player reads over the Level, in the middle from left to right.
/// </summary>
/// <remarks>
/// <see cref="RaidResultNotice"/> and <see cref="Raiders.DownedNotice"/> use it. The words do not stop the mouse.
/// </remarks>
public static class CentredLabel
{
    /// <param name="height">Where the words start, as a share of the screen's height.</param>
    public static Label Make(string name, float height, int fontSize)
    {
        var label = new Label
        {
            Name = name,
            HorizontalAlignment = HorizontalAlignment.Center,
            AnchorRight = 1,
            AnchorTop = height,
            AnchorBottom = height,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }
}
