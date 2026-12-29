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

    private static readonly string[] LinesSign = [".......", "#######", ".......", "#######", ".......", "#######", "......."];
    private static readonly string[] RingSign = [".#####.", "#.....#", "#.....#", "#.....#", "#.....#", "#.....#", ".#####."];
    private static readonly string[] WedgeSign = [".......", "...#...", "..#.#..", ".#...#.", "#.....#", ".......", "......."];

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
        DrawRect(new Rect2(-10, -2, 4, 4), Wood);
        DrawRect(new Rect2(-6, -6, 12, 12), Metal);
        DrawRect(new Rect2(-5, -5, 10, 10), Dark);
        DrawRect(new Rect2(6, -7, 3, 14), Metal);
        DrawRect(new Rect2(9, -6, 2, 12), _shown.Colour);
        var sign = _shown.Kind switch
        {
            BanelampKind.Lines => LinesSign,
            BanelampKind.Ring => RingSign,
            _ => WedgeSign,
        };
        for (var y = 0; y < sign.Length; y++)
        {
            for (var x = 0; x < sign[y].Length; x++)
            {
                if (sign[y][x] is '#')
                {
                    DrawRect(new Rect2(x - 3.5f, y - 3.5f, 1, 1), _shown.Colour.Lightened(0.35f));
                }
            }
        }
    }
}
