// PROTOTYPE, throwaway. See Main.cs.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class FloorTile : Node2D
{
    public override void _Draw()
    {
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
                DrawRect(new Rect2(x * 80 + 1, y * 80 + 1, 78, 78), (x + y) % 2 == 0 ? new Color(0.42f, 0.42f, 0.45f) : new Color(0.38f, 0.38f, 0.42f));
    }
}

public partial class Dot : Node2D
{
    public float Radius; public Color Fill; public bool Nose, Spiky;
    public override void _Draw()
    {
        if (Spiky)
        {
            var pts = Enumerable.Range(0, 16).Select(i => Vector2.Right.Rotated(i * Mathf.Tau / 16) * (i % 2 == 0 ? Radius * 1.25f : Radius * 0.8f)).ToArray();
            DrawColoredPolygon(pts, Fill);
        }
        else DrawCircle(Vector2.Zero, Radius, Fill);
        if (Nose) DrawLine(Vector2.Zero, new Vector2(Radius + 7, 0), Fill.Lightened(0.4f), 5);
    }
}

// Casts a ray at (and just past) every wall corner and fills the triangles between the hits.
public partial class FanNode : Node2D
{
    readonly List<(Vector2 A, Vector2 B)> segs = new();
    readonly List<float> angles = new();
    Vector2[] points = Array.Empty<Vector2>();

    public void Build(Vector2 eye, IEnumerable<Rect2> rects, bool farFacesOnly)
    {
        segs.Clear(); angles.Clear();
        foreach (var r in rects)
        {
            Vector2 a = r.Position, c = r.End, b = new(c.X, a.Y), d = new(a.X, c.Y);
            void Seg(Vector2 p, Vector2 q, bool near) { if (!farFacesOnly || !near) segs.Add((p - eye, q - eye)); }
            Seg(a, b, eye.Y < a.Y); Seg(b, c, eye.X > c.X); Seg(c, d, eye.Y > c.Y); Seg(d, a, eye.X < a.X);
            foreach (var p in new[] { a, b, c, d })
            {
                float t = (p - eye).Angle();
                angles.Add(t - 0.0002f); angles.Add(t); angles.Add(t + 0.0002f);
            }
        }
        angles.Sort();
        points = new Vector2[angles.Count + 1];
        points[0] = eye;
        for (int i = 0; i < angles.Count; i++)
        {
            var dir = Vector2.Right.Rotated(angles[i]);
            float best = 4000;
            foreach (var (p, q) in segs)
            {
                var e = q - p; float den = dir.Cross(e);
                if (Mathf.Abs(den) < 1e-6f) continue;
                float t = p.Cross(e) / den, u = p.Cross(dir) / den;
                if (t > 0 && t < best && u >= -1e-4f && u <= 1.0001f) best = t;
            }
            points[i + 1] = eye + dir * best;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        int n = points.Length - 1;
        if (n < 3) return;
        var idx = new int[n * 3];
        for (int i = 0; i < n; i++) { idx[i * 3] = 0; idx[i * 3 + 1] = i + 1; idx[i * 3 + 2] = (i + 1) % n + 1; }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), idx, points, Enumerable.Repeat(Colors.White, points.Length).ToArray());
    }
}
