using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Shows a small "E" and a word, such as "Switch", adjacent to the object that the player can use. The player also sees
/// it in Darkness.
/// </summary>
/// <remarks>
/// <see cref="Hands"/> selects the object and the word. <see cref="Raider"/> adds this prompt only for the player at this
/// computer.
/// </remarks>
public partial class UsePrompt : CanvasLayer
{
    // Over the cover that hides what is outside Line of Sight.
    private const int AboveTheCover = 2;
    private const int FontSize = 10;
    private const int KeySize = 12;
    private const int Gap = 3;
    private const float Border = 1.5f;
    // From the middle of the line down to where letters stand, which centres a capital E in the key.
    private const int Baseline = 3;

    private static readonly Vector2 Beside = new(14, -14);
    private static readonly Color Writing = new(1, 1, 1, 0.8f);
    private static readonly Color Backing = new(0, 0, 0, 0.5f);

    private readonly Node2D _drawing = new();

    private Usage? _shown;

    /// <summary>The word the prompt shows now, empty when it is hidden.</summary>
    public string Word => _shown switch
    {
        null => "",
        Usage.PutDown => "Put down",
        var usage => usage.ToString()!,
    };

    public override void _Ready()
    {
        Layer = AboveTheCover;
        _drawing.Draw += DrawPrompt;
        AddChild(_drawing);
    }

    /// <summary>Shows the prompt beside the thing, or hides it when there is nothing to point at or to say.</summary>
    public void PointAt(IUsable? thing, Usage? usage)
    {
        if (thing is not null)
        {
            _drawing.Position = _drawing.GetViewport().GetCanvasTransform() * thing.Centre + Beside;
        }

        if (usage != _shown)
        {
            _shown = usage;
            _drawing.QueueRedraw();
        }
    }

    private void DrawPrompt()
    {
        if (_shown is null)
        {
            return;
        }

        var font = ThemeDB.FallbackFont;
        var wordWidth = Mathf.Ceil(font.GetStringSize(Word, fontSize: FontSize).X);
        var top = -KeySize / 2;
        _drawing.DrawRect(new Rect2(0, top, KeySize + Gap + wordWidth + Gap, KeySize), Backing);
        // Thicker than a pixel, or a window that shrinks its content by a fraction can drop a side.
        _drawing.DrawRect(new Rect2(0, top, KeySize, Border), Writing);
        _drawing.DrawRect(new Rect2(0, top + KeySize - Border, KeySize, Border), Writing);
        _drawing.DrawRect(new Rect2(0, top, Border, KeySize), Writing);
        _drawing.DrawRect(new Rect2(KeySize - Border, top, Border, KeySize), Writing);

        var letterWidth = font.GetStringSize("E", fontSize: FontSize).X;
        _drawing.DrawString(font, new Vector2(Mathf.Round((KeySize - letterWidth) / 2), Baseline), "E",
            fontSize: FontSize, modulate: Writing);
        _drawing.DrawString(font, new Vector2(KeySize + Gap, Baseline), Word, fontSize: FontSize, modulate: Writing);
    }
}
