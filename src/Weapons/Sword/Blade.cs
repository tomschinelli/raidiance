using Godot;

namespace Raidiance.Weapons;

/// <summary>
/// The blade of a <see cref="Sword"/>. It is solid violet Light, and it exists only during a <see cref="Swing"/> and for
/// a moment after it.
/// </summary>
/// <remarks>
/// The node is at the hand that holds the hilt. The blade grows out of the hilt when it starts to shine, and goes back
/// into the hilt at the end. The Sword tells it where its tip is.
/// </remarks>
public partial class Blade : Node2D
{
    private const float GrowSeconds = 0.05f;
    private const float ShrinkSeconds = 0.1f;

    // From the outside to the middle: how many pixels to each side of the middle, and the colour. The dark rim keeps the
    // blade apart from the crescent behind it.
    private static readonly (int Pixels, Color Colour)[] Layers =
    [
        (3, new Color(0.09f, 0.04f, 0.26f, 0.8f)),
        (2, new Color(0.48f, 0.34f, 0.95f)),
        (1, new Color(0.7f, 0.61f, 1)),
        (0, new Color(0.95f, 0.92f, 1)),
    ];

    private float _secondsShone;
    private float _secondsLeft;

    /// <summary>In pixels, once it has grown.</summary>
    public float Length { get; private set; }

    public override void _Ready() => Hide();

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        _secondsShone += (float)delta;
        _secondsLeft -= (float)delta;
        Visible = _secondsLeft > 0;
        QueueRedraw();
    }

    // Drawn to the right, and turned as a whole.
    public override void _Draw()
    {
        var shownShare = Mathf.Clamp(Mathf.Min(_secondsShone / GrowSeconds, _secondsLeft / ShrinkSeconds), 0, 1);
        var shownLength = Mathf.Round(Length * shownShare);
        foreach (var (pixels, colour) in Layers)
        {
            // An outer layer is shorter than the one inside it, which makes the tip pointed.
            var layerLength = Mathf.Max(shownLength - 3 * pixels, 0);
            DrawRect(new Rect2(0, -pixels - 0.5f, layerLength, 2 * pixels + 1), colour);
        }
    }

    /// <summary>Until told otherwise. It does not grow again if it still shines.</summary>
    public void Shine()
    {
        if (!Visible)
        {
            _secondsShone = 0;
        }

        _secondsLeft = float.PositiveInfinity;
        Show();
    }

    public void GoOutIn(float seconds) => _secondsLeft = seconds;

    /// <param name="tip">In the space of the Sword, as the position of this node.</param>
    public void ReachTo(Vector2 tip)
    {
        Rotation = Position.AngleToPoint(tip);
        Length = Position.DistanceTo(tip);
    }
}
