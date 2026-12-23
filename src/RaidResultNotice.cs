using Godot;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// Shows the <see cref="RaidResult"/> to each player in large words over the Level, from the end of the Raid until the
/// Party is back in the Lobby.
/// </summary>
/// <remarks>
/// <see cref="Game"/> has one on each computer. A Downed Raider sees it together with
/// <see cref="Raiders.DownedNotice"/>, so the two are at different heights of the screen.
/// </remarks>
public partial class RaidResultNotice : CanvasLayer
{
    private const int FontSize = 48;
    // As a share of the screen's height. Above the middle, where the player's own Raider is.
    private const float Height = 0.25f;

    private readonly Label _words = new()
    {
        Name = "Words",
        HorizontalAlignment = HorizontalAlignment.Center,
        AnchorRight = 1,
        AnchorTop = Height,
        AnchorBottom = Height,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public override void _Ready()
    {
        Layer = LineOfSight.LayerAboveTheCover;
        Visible = false;
        _words.AddThemeFontSizeOverride("font_size", FontSize);
        AddChild(_words);
    }

    public void Show(RaidResult result)
    {
        _words.Text = result.InWords();
        Show();
    }
}
