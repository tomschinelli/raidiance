using Godot;
using Raidiance.Prototype;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Shows a button and a word, such as "Switch", adjacent to the Usable that the player can use. The button is a small
/// "E", or the PlayStation symbol for Cross while the player uses a joypad. The player also sees it in Darkness.
/// While the player revives a Downed Raider, a ring fills around the button.
/// </summary>
/// <remarks>
/// <see cref="Hands"/> selects the Usable and the word. <see cref="RaiderPlayerController"/> adds this prompt
/// only for the player at this computer. <see cref="ReviveRing"/> draws the ring.
/// </remarks>
public partial class UsePrompt : CanvasLayer
{
    private const int FontSize = 10;
    private const int KeySize = 12;
    // From the middle of the line up to the upper side of the key.
    private const int KeyTop = -KeySize / 2;
    private const int Gap = 3;
    private const float Border = 1.5f;
    // The arms of the cross, from the middle of its round button.
    private const float CrossReach = 2.5f;
    private const int CirclePoints = 32;
    // Clear of the corners of the key.
    private const float RingRadius = 11;
    private const float RingWidth = 2.5f;
    // Leaves room for the ring between the key and the word.
    private const int GapForRing = 9;
    // From the middle of the line down to where letters stand, which centres a capital E in the key.
    private const int Baseline = 3;

    private static readonly Vector2 Beside = new(14, -14);
    private static readonly Color Writing = new(1, 1, 1, 0.8f);
    private static readonly Color Backing = new(0, 0, 0, 0.5f);

    private readonly Node2D _drawing = new();

    private readonly ReviveRing _ring = new(RingRadius, RingWidth)
    {
        Name = "Ring",
        Position = new Vector2(KeySize / 2f, 0),
        Visible = false,
    };

    private Usage? _shown;
    // PROTOTYPE
    private BanelampKind? _shownBanelamp;
    private bool _showsJoypad;

    /// <summary>The word the prompt shows now, empty when it is hidden.</summary>
    public string Word => _shown switch
    {
        null => "",
        Usage.PutDown => "Put down",
        Usage.Take => $"Take {_shownBanelamp}",
        var usage => usage.ToString()!,
    };

    /// <summary>How far the ring is filled, from 0 to 1, or nothing while the player revives no one.</summary>
    public float? ReviveProgress => _ring.Progress;

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        _drawing.Draw += DrawPrompt;
        _drawing.AddChild(_ring);
        AddChild(_drawing);
    }

    /// <summary>Shows the prompt beside the thing, or hides it when there is nothing to point at or to say.</summary>
    public void PointAt(IUsable? thing, Usage? usage, float? reviveProgress = null)
    {
        _ring.Progress = reviveProgress;
        if (thing is not null)
        {
            _drawing.Position = _drawing.GetViewport().GetCanvasTransform() * thing.Centre + Beside;
        }

        var banelamp = (thing as Banelamp)?.Kind;
        if (usage != _shown || banelamp != _shownBanelamp)
        {
            _shown = usage;
            _shownBanelamp = banelamp;
            _drawing.QueueRedraw();
        }
    }

    /// <summary>Shows Cross for a joypad, and "E" for the keyboard.</summary>
    public void ShowButtonOf(bool isJoypad)
    {
        if (isJoypad != _showsJoypad)
        {
            _showsJoypad = isJoypad;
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
        var gap = _shown is Usage.Revive ? GapForRing : Gap;
        _drawing.DrawRect(new Rect2(0, KeyTop, KeySize + gap + wordWidth + Gap, KeySize), Backing);
        if (_showsJoypad)
        {
            DrawCrossButton();
        }
        else
        {
            DrawEKey(font);
        }

        _drawing.DrawString(font, new Vector2(KeySize + gap, Baseline), Word, fontSize: FontSize, modulate: Writing);
    }

    private void DrawEKey(Font font)
    {
        // Thicker than a pixel, or a window that shrinks its content by a fraction can drop a side.
        _drawing.DrawRect(new Rect2(0, KeyTop, KeySize, Border), Writing);
        _drawing.DrawRect(new Rect2(0, KeyTop + KeySize - Border, KeySize, Border), Writing);
        _drawing.DrawRect(new Rect2(0, KeyTop, Border, KeySize), Writing);
        _drawing.DrawRect(new Rect2(KeySize - Border, KeyTop, Border, KeySize), Writing);

        var letterWidth = font.GetStringSize("E", fontSize: FontSize).X;
        _drawing.DrawString(font, new Vector2(Mathf.Round((KeySize - letterWidth) / 2), Baseline), "E",
            fontSize: FontSize, modulate: Writing);
    }

    private void DrawCrossButton()
    {
        var middle = new Vector2(KeySize / 2f, 0);
        _drawing.DrawArc(middle, (KeySize - Border) / 2, 0, Mathf.Tau, CirclePoints, Writing, Border, antialiased: true);
        foreach (var arm in new[] { new Vector2(CrossReach, CrossReach), new Vector2(CrossReach, -CrossReach) })
        {
            _drawing.DrawLine(middle - arm, middle + arm, Writing, Border, antialiased: true);
        }
    }
}
