using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Shows the word "Downed" to a player while their own Raider is Downed, and a ring while another Raider revives them. No
/// other player sees it.
/// </summary>
/// <remarks>
/// <see cref="Raider"/> adds it only for the player at this computer. <see cref="Sight.LineOfSight"/> removes most
/// of the color from the picture at the same time. <see cref="ReviveRing"/> draws the ring.
/// </remarks>
public partial class DownedNotice : CanvasLayer
{
    // Over the cover that hides what is outside Line of Sight.
    private const int AboveTheCover = 2;
    private const int FontSize = 24;
    // As a share of the screen's height. Below the middle, where the Raider lies.
    private const float Height = 0.68f;

    // Around the Raider, who is in the middle of the screen.
    private const float RingRadius = 44;
    private const float RingWidth = 4;

    private static readonly Color Writing = new(1, 1, 1, 0.7f);

    private readonly ReviveRing _ring = new(RingRadius, RingWidth) { Name = "Ring", Visible = false };

    /// <summary>How far the Raider who revives them is, from 0 to 1, or nothing when no one does.</summary>
    public float? ReviveProgress
    {
        get => _ring.Progress;
        set
        {
            _ring.Position = _ring.GetViewportRect().Size / 2;
            _ring.Progress = value;
        }
    }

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
        AddChild(_ring);
    }
}
