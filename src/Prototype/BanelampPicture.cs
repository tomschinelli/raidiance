using Godot;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. A stand-in for the picture of a <see cref="Banelamp"/>, on the floor and in the hands of a Raider. The sign
/// on its top shows which one it is.
/// </summary>
/// <remarks>It is drawn by code and faces right, like all characters.</remarks>
public partial class BanelampPicture : Node2D
{
    private static readonly Color Wood = new(0.42f, 0.3f, 0.22f);
    private static readonly Color Dark = new(0.13f, 0.11f, 0.17f);
    private static readonly Color Metal = new(0.55f, 0.52f, 0.62f);

    private (BanelampKind Kind, Color Colour) _shown;

    public void ShowKind(BanelampKind kind, Color colour)
    {
        if (_shown != (kind, colour))
        {
            _shown = (kind, colour);
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        // The bar goes from one hand of the Raider to the other.
        DrawRect(new Rect2(-11, -14, 5, 28), Dark);
        DrawRect(new Rect2(-10, -13, 3, 26), Wood);
        DrawRect(new Rect2(-7, -7, 14, 14), Metal);
        DrawRect(new Rect2(-6, -6, 12, 12), Dark);
        DrawRect(new Rect2(7, -6, 3, 12), Brighter(_shown.Colour, 1.5f));
        DrawSign(Brighter(_shown.Colour.Lightened(0.35f), 2.5f));
    }

    // --- Helpers ---

    // Strokes and not pixels, because pixels fall apart when the Raider turns.
    private void DrawSign(Color colour)
    {
        const float strokeWidth = 2;
        switch (_shown.Kind)
        {
            case BanelampKind.Lines:
                foreach (var y in new[] { -4, 0, 4 })
                {
                    DrawLine(new Vector2(-5, y), new Vector2(5, y), colour, strokeWidth);
                }

                break;
            case BanelampKind.Ring:
                DrawArc(Vector2.Zero, 3.5f, 0, Mathf.Tau, pointCount: 16, colour, strokeWidth);
                break;
            default:
                DrawPolyline([new Vector2(-5, 3), new Vector2(0, -3), new Vector2(5, 3)], colour, strokeWidth);
                break;
        }
    }

    // Above 1, because a faint Light makes it darker again. So one still sees it on a Banelamp that lies in the dark.
    private static Color Brighter(Color colour, float times) => new(colour.R * times, colour.G * times, colour.B * times);
}
