using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Shows the word "Downed" to a player while their own Raider is Downed. No other player sees it.
/// </summary>
/// <remarks>
/// <see cref="Raider"/> adds it only for the player at this computer. <see cref="Sight.LineOfSight"/> washes out the
/// colors of the picture at the same time.
/// </remarks>
public partial class DownedNotice : CanvasLayer
{
    // Over the cover that hides what is outside Line of Sight.
    private const int AboveTheCover = 2;
    private const int FontSize = 24;
    // As a share of the screen's height. Below the middle, where the Raider lies.
    private const float Height = 0.68f;

    private static readonly Color Writing = new(1, 1, 1, 0.7f);

    public override void _Ready()
    {
        Layer = AboveTheCover;
        var word = new Label
        {
            Name = "Word",
            Text = "Downed",
            HorizontalAlignment = HorizontalAlignment.Center,
            AnchorRight = 1,
            AnchorTop = Height,
            AnchorBottom = Height,
            Modulate = Writing,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        word.AddThemeFontSizeOverride("font_size", FontSize);
        AddChild(word);
    }
}
