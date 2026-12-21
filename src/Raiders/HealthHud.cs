using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Shows a player the Health of their own Raider: a small bar at the bottom left, and a red edge around the screen.
/// </summary>
/// <remarks>
/// <para>The bar has a mark at each third, because each Strike removes one third. This class only adds light to the
/// picture. Thus, it never makes the view darker.</para>
/// <para><see cref="RaiderHealth"/> has the value, and <see cref="RedEdge"/> calculates how red the edge is.</para>
/// </remarks>
public partial class HealthHud : CanvasLayer
{
    // Over the cover that hides what is outside Line of Sight.
    private const int AboveTheCover = 2;
    private const float Margin = 16;
    private const float BarWidth = 96;
    private const float BarHeight = 6;
    private const float EdgeDepth = 140;
    private const float DimAtFull = 0.18f;
    private const float ShownBelowFull = 0.55f;
    private const float EmptyPart = 0.07f;

    private static readonly Color Red = new(1, 0.1f, 0.08f);

    private readonly RaiderHealth _health;
    private readonly RedEdge _edge = new();
    private readonly Node2D _drawing = new();

    public HealthHud(RaiderHealth health) => _health = health;

    /// <summary>A Strike came from this direction, seen from the Raider.</summary>
    public void Flash(Vector2 towards) => _edge.Flash(towards);

    public override void _Ready()
    {
        Layer = AboveTheCover;
        _drawing.Draw += Draw;
        _drawing.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        AddChild(_drawing);
    }

    public override void _Process(double delta)
    {
        _edge.Tick((float)delta);
        _drawing.QueueRedraw();
    }

    private void Draw()
    {
        var screen = _drawing.GetViewportRect().Size;
        foreach (var side in RedEdge.Sides)
        {
            DrawEdge(screen, side, _edge.Strength(side, _health.Fraction));
        }

        DrawBar(screen);
    }

    private void DrawEdge(Vector2 screen, Vector2 side, float strength)
    {
        if (strength <= 0)
        {
            return;
        }

        var start = new Vector2(side.X > 0 ? screen.X : 0, side.Y > 0 ? screen.Y : 0);
        var end = start + new Vector2(side.Y != 0 ? screen.X : 0, side.X != 0 ? screen.Y : 0);
        var inwards = -side * EdgeDepth;
        var clear = Red with { A = 0 };
        var strong = Red with { A = strength };
        _drawing.DrawPolygon(
            [start, end, end + inwards, start + inwards],
            [strong, strong, clear, clear]);
    }

    private void DrawBar(Vector2 screen)
    {
        var bar = new Rect2(Margin, screen.Y - Margin - BarHeight, BarWidth, BarHeight);
        var visibility = _health.Fraction >= 1 ? DimAtFull : ShownBelowFull;
        _drawing.DrawRect(bar, Colors.White with { A = EmptyPart });
        _drawing.DrawRect(new Rect2(bar.Position, bar.Size with { X = bar.Size.X * _health.Fraction }),
            Colors.White with { A = visibility });
        for (var mark = 1; mark < RaiderHealth.StrikesToEmpty; mark++)
        {
            var x = bar.Position.X + bar.Size.X * mark / RaiderHealth.StrikesToEmpty;
            _drawing.DrawLine(new Vector2(x, bar.Position.Y - 2), new Vector2(x, bar.End.Y + 2),
                Colors.White with { A = visibility }, 1);
        }
    }
}
