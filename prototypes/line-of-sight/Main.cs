// PROTOTYPE, throwaway. Question (issue #13): which way of drawing each Raider's
// Line of Sight on screen actually works in Godot 4.8?
// Three ways to make the same mask, switchable with the left/right arrow keys:
//   A  sight light in a SubViewport that shares the Level's World2D
//   B  sight light in a SubViewport with its own World2D and copied occluders
//   C  CPU visibility polygon, drawn into a SubViewport
using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

public partial class Main : Node2D
{
    enum Variant { A, B, C, Off }
    static readonly string[] VariantNames = { "A  sight light, shared world", "B  sight light, own world", "C  CPU polygon", "Off  no Line of Sight" };
    static readonly string[] LookNames = { "faint glow", "blurred glow", "Twilight only, no glow", "faint glow, darker", "black" };

    const uint MaskLayer = 1u << 19;   // visibility layer and light mask of the mask surface
    const int WallOccluder = 1, PostOccluder = 2;
    static readonly Vector2 World = new(2240, 1480);

    class Block { public Rect2 Rect; public Node2D Node; public LightOccluder2D Copy; public bool Crate; }
    class Lamp { public PointLight2D Light; public float Reach; public bool Switchable; public Node2D Node; public float ConeHalf = Mathf.Pi; }
    class Actor { public Node2D Node; public Vector2[] Path; public float Speed; public int Leg; public Lamp Carries; public bool Exposed, InSight, Enemy, SeesYou; }
    class ShotFx { public PointLight2D Light; public Vector2 To; public float Linger = 0.5f; public Lamp Lamp; }

    readonly List<Block> blocks = new();
    readonly List<Lamp> lamps = new();
    readonly List<Actor> actors = new();
    readonly List<ShotFx> shots = new();
    readonly List<Lamp> stress = new();
    readonly List<OccluderPolygon2D> wallPolys = new();
    readonly List<Func<string>> labels = new();

    CharacterBody2D raider;
    Dot raiderDot;
    Camera2D camera;
    ShaderMaterial characterMat, compositeMat;
    ColorRect composite;
    SubViewport vpA, vpB, vpC;
    PointLight2D sightA, sightB;
    FanNode fan;
    Markers markers;
    Label hud;
    HFlowContainer bar;
    ImageTexture radial, cone, white;
    Block grabbed;
    float shotCooldown;

    Variant variant = Variant.A;
    int look = 3;
    static readonly string[] SideFadeNames = { "wide", "narrow", "medium" };
    int fovIndex, sideFade, twilightStep;
    CanvasModulate twilight;
    bool raiderExposed;
    bool distanceFade = Settings.StartWithDistanceFade, nearCircle = Settings.StartWithCloseCircle;
    ShaderMaterial surfaceMat, fanMat;
    float FovHalf => Settings.FovDegrees[fovIndex] >= 360 ? 3.2f : Mathf.DegToRad(Settings.FovDegrees[fovIndex] / 2);
    float NearRadius => nearCircle ? Settings.CloseCircle : 26;
    bool transparentShadow = true, wallTops = true, soft = true, rules, frozen, capturing;
    float maskScale = 1f;
    double polygonMs;

    SubViewport ActiveMask => variant switch { Variant.A => vpA, Variant.B => vpB, Variant.C => vpC, _ => null };

    public override void _Ready()
    {
        radial = LightTexture(false); cone = LightTexture(true);
        var img = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8); img.Fill(Colors.White);
        white = ImageTexture.CreateFromImage(img);

        twilight = new CanvasModulate(); AddChild(twilight);
        characterMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://character.gdshader") };
        compositeMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://composite.gdshader") };

        BuildLevel();
        BuildCharacters();
        BuildMasks();
        BuildHud();

        // The mask has to use exactly the transform the Level is drawn with this frame.
        RenderingServer.FramePreDraw += SyncMask;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        foreach (var vp in new[] { vpA, vpB, vpC }) RenderingServer.ViewportSetMeasureRenderTime(vp.GetViewportRid(), true);
        Apply();

        var dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="));
        if (dir != null) _ = Capture(dir["--capture=".Length..]);
    }

    public override void _ExitTree() => RenderingServer.FramePreDraw -= SyncMask;

    // ---------- Level ----------

    void BuildLevel()
    {
        // Small floor tiles: one canvas item takes at most 15 lights.
        for (int x = 0; x < World.X; x += 160)
            for (int y = 0; y < World.Y; y += 160)
                AddChild(new FloorTile { Position = new Vector2(x, y) });

        void W(float x, float y, float w, float h) => AddBlock(new Rect2(x, y, w, h), false);
        W(0, 0, 2240, 40); W(0, 1440, 2240, 40); W(0, 0, 40, 1480); W(2200, 0, 40, 1480);
        W(860, 0, 40, 300); W(860, 440, 40, 560); W(860, 1140, 40, 340);
        W(1480, 0, 40, 520); W(1480, 660, 40, 820);
        W(0, 760, 380, 40); W(520, 760, 360, 40);
        W(880, 800, 220, 40); W(1240, 800, 260, 40);
        W(1500, 900, 300, 40); W(1940, 900, 300, 40);
        W(300, 300, 60, 60); W(560, 300, 60, 60); W(300, 520, 60, 60); W(560, 520, 60, 60);
        W(1760, 360, 180, 30); W(1760, 360, 30, 180);
        AddBlock(new Rect2(1130, 330, 56, 56), true);
        AddBlock(new Rect2(1270, 560, 56, 56), true);
        AddBlock(new Rect2(420, 1120, 56, 56), true);

        AddLamp(new(460, 180), 380, new Color(1f, 0.85f, 0.6f), post: true);
        AddLamp(new(1180, 160), 420, new Color(0.7f, 0.85f, 1f), post: true);
        AddLamp(new(1370, 700), 300, new Color(1f, 0.8f, 0.5f), post: true, switchable: true);
        AddLamp(new(2060, 240), 400, new Color(1f, 0.6f, 0.5f), post: true);
        AddLamp(new(200, 1200), 380, new Color(0.7f, 1f, 0.8f), post: true, switchable: true);
        var c = AddLamp(new(1170, 1400), 620, new Color(1f, 1f, 0.85f), post: false);
        c.Light.Texture = cone; c.Light.Rotation = -Mathf.Pi / 2; c.ConeHalf = 0.5f;
    }

    static Vector2[] RectPoly(Vector2 s) => new Vector2[] { new(0, 0), new(s.X, 0), s, new(0, s.Y) };

    void AddBlock(Rect2 r, bool crate)
    {
        var body = new StaticBody2D { Position = r.Position };
        body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size }, Position = r.Size / 2 });
        body.AddChild(new Polygon2D { Polygon = RectPoly(r.Size), Color = crate ? new Color(0.75f, 0.55f, 0.35f) : new Color(0.62f, 0.64f, 0.7f) });
        var poly = new OccluderPolygon2D { Polygon = RectPoly(r.Size) };
        wallPolys.Add(poly);
        body.AddChild(new LightOccluder2D { Occluder = poly, OccluderLightMask = WallOccluder | (int)MaskLayer });
        AddChild(body);
        blocks.Add(new Block { Rect = r, Node = body, Crate = crate });
    }

    Lamp AddLamp(Vector2 at, float reach, Color color, bool post, bool switchable = false)
    {
        var node = new Node2D { Position = at };
        var light = MakeLight(reach, color, radial);
        node.AddChild(light);
        if (post)
        {
            // A standing Light Source: blocks movement, Shots and other Light, but not Line of Sight.
            // Culling the faces seen from inside keeps it from shadowing its own Light.
            var pts = Enumerable.Range(0, 10).Select(i => Vector2.Right.Rotated(i * Mathf.Tau / 10) * 13).ToArray();
            node.AddChild(new LightOccluder2D
            {
                Occluder = new OccluderPolygon2D { Polygon = pts, CullMode = OccluderPolygon2D.CullModeEnum.Clockwise },
                OccluderLightMask = PostOccluder,
            });
            var body = new StaticBody2D { CollisionLayer = 2 };
            body.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 13 } });
            node.AddChild(body);
        }
        node.AddChild(new Dot { Radius = post ? 13 : 8, Fill = color, Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded } });
        AddChild(node);
        var lamp = new Lamp { Light = light, Reach = reach, Switchable = switchable, Node = node };
        lamps.Add(lamp);
        return lamp;
    }

    PointLight2D MakeLight(float reach, Color color, Texture2D tex) => new()
    {
        Texture = tex, TextureScale = reach * 2 / tex.GetWidth(), Color = color, Energy = 1.1f,
        ShadowEnabled = true, ShadowItemCullMask = WallOccluder | PostOccluder,
        ShadowFilter = Light2D.ShadowFilterEnum.Pcf5, ShadowFilterSmooth = 1.5f,
        RangeItemCullMask = 1, ShadowColor = new Color(0, 0, 0, transparentShadow ? 0 : 1),
    };

    // Falloff is in the alpha, because light_only characters take their opacity from it.
    static ImageTexture LightTexture(bool isCone)
    {
        const int n = 512;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var v = new Vector2(x + 0.5f - n / 2, y + 0.5f - n / 2) / (n / 2);
                float a = Mathf.Pow(Mathf.Clamp(1 - v.LengthSquared(), 0, 1), 1.3f);
                if (isCone) a *= 1 - Mathf.SmoothStep(0.42f, 0.55f, Mathf.Abs(v.Angle()));
                img.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        return ImageTexture.CreateFromImage(img);
    }

    // ---------- Characters ----------

    void BuildCharacters()
    {
        raider = new CharacterBody2D { Position = new(460, 420), MotionMode = CharacterBody2D.MotionModeEnum.Floating, CollisionMask = 3, ZIndex = 5 };
        raider.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 14 } });
        raider.CollisionLayer = 4;
        // Your own Raider is always drawn: dim in Darkness, bright when exposed.
        raiderDot = new Dot { Radius = 14, Fill = new Color(0.35f, 0.75f, 1f), Nose = true };
        raider.AddChild(raiderDot);
        camera = new Camera2D();
        raider.AddChild(camera);
        AddChild(raider);

        Actor A(bool isRaider, float speed, params Vector2[] path)
        {
            var dot = new Dot { Radius = isRaider ? 14 : 17, Fill = isRaider ? new Color(0.3f, 0.85f, 0.5f) : new Color(0.9f, 0.25f, 0.35f), Nose = true, Spiky = !isRaider, Material = characterMat, Position = path[0], ZIndex = 4 };
            AddChild(dot);
            var a = new Actor { Node = dot, Path = path, Speed = speed, Enemy = !isRaider };
            actors.Add(a);
            return a;
        }
        // Party members; the first one carries a portable Light Source.
        var carrier = A(true, 70, new(760, 370), new(1000, 370), new(1000, 700), new(1170, 700), new(1170, 900), new(1170, 700), new(1000, 700), new(1000, 370));
        carrier.Carries = AddLamp(carrier.Node.Position + new Vector2(12, 0), 220, new Color(1f, 0.9f, 0.7f), post: false);
        A(true, 80, new(1000, 1100), new(1380, 1100), new(1380, 1300), new(1000, 1300));
        // Stalkers.
        A(false, 90, new(460, 240), new(700, 240), new(700, 640), new(230, 640), new(230, 240));
        A(false, 110, new(450, 640), new(450, 900), new(300, 1000), new(600, 1000), new(450, 900));
        A(false, 100, new(1000, 240), new(1380, 240), new(1380, 460), new(1000, 460));
        A(false, 90, new(1620, 200), new(1620, 600), new(1380, 600), new(1620, 600));
        A(false, 90, new(1870, 480), new(2100, 480), new(2100, 150), new(1650, 150));
        A(false, 100, new(1060, 1000), new(1300, 1000), new(1300, 1380), new(1060, 1380));
    }

    // ---------- The three masks ----------

    void BuildMasks()
    {
        GetViewport().CanvasCullMask = ~MaskLayer;
        surfaceMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://mask_surface.gdshader") };
        fanMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://mask_fan.gdshader") };

        // A: same world, only the mask layer is drawn.
        vpA = MaskViewport(); vpA.World2D = GetViewport().World2D; vpA.CanvasCullMask = MaskLayer;
        var surface = Surface();
        surface.LightMask = (int)MaskLayer; surface.VisibilityLayer = MaskLayer; surface.ZIndex = 10;
        // A CanvasItem is culled if any parent is on another layer, so this one gets no CanvasItem parent.
        var holder = new Node(); AddChild(holder); holder.AddChild(surface);
        // An item only receives Shadow when its light_mask also overlaps the Light's shadow mask, so the walls
        // carry this bit too. Without it the mask is plain white and hides nothing.
        sightA = SightLight(); sightA.RangeItemCullMask = (int)MaskLayer; sightA.ShadowItemCullMask = (int)MaskLayer;
        AddChild(sightA);

        // B: own world, every occluder exists twice.
        vpB = MaskViewport(); vpB.World2D = new World2D();
        vpB.AddChild(Surface());
        sightB = SightLight(); vpB.AddChild(sightB);
        for (int i = 0; i < blocks.Count; i++)
        {
            blocks[i].Copy = new LightOccluder2D { Occluder = wallPolys[i], OccluderLightMask = WallOccluder, Position = blocks[i].Rect.Position };
            vpB.AddChild(blocks[i].Copy);
        }

        // C: own world, only a triangle fan.
        vpC = MaskViewport(); vpC.World2D = new World2D();
        var black = new ColorRect { Size = World, Color = Colors.Black }; vpC.AddChild(black);
        fan = new FanNode { Material = fanMat }; vpC.AddChild(fan);

        var layer = new CanvasLayer { Layer = 1 };
        AddChild(layer);
        composite = new ColorRect { Material = compositeMat, MouseFilter = Control.MouseFilterEnum.Ignore };
        composite.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(composite);

        var top = new CanvasLayer { Layer = 2, FollowViewportEnabled = true };
        AddChild(top);
        markers = new Markers { Game = this };
        top.AddChild(markers);
    }

    SubViewport MaskViewport()
    {
        var vp = new SubViewport { Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(vp);
        return vp;
    }

    ColorRect Surface() => new() { Size = World, Material = surfaceMat, MouseFilter = Control.MouseFilterEnum.Ignore };

    PointLight2D SightLight() => new()
    {
        Texture = white, TextureScale = 5000f / 64, ShadowEnabled = true,
        ShadowItemCullMask = WallOccluder, ShadowColor = new Color(0, 0, 0, 1), ShadowFilterSmooth = 1.5f,
    };

    void SyncMask()
    {
        var vp = ActiveMask;
        if (vp == null) return;
        var root = GetViewport();
        Vector2 logical = root.GetVisibleRect().Size;
        Vector2 window = GetWindow().Size;
        var size = new Vector2I(Math.Max(8, (int)(window.X * maskScale)), Math.Max(8, (int)(window.Y * maskScale)));
        if (vp.Size != size) vp.Size = size;
        vp.CanvasTransform = root.CanvasTransform.Scaled(new Vector2(size.X / logical.X, size.Y / logical.Y));
    }

    void UpdateMask()
    {
        Vector2 eye = raider.GlobalPosition;
        if (!capturing) raiderDot.Rotation = (GetGlobalMousePosition() - eye).Angle();
        foreach (var m in new[] { surfaceMat, fanMat })
        {
            m.SetShaderParameter("eye", eye);
            m.SetShaderParameter("facing", raiderDot.Rotation);
            m.SetShaderParameter("half_angle", FovHalf);
            m.SetShaderParameter("side_fade", Settings.SideFades[sideFade]);
            m.SetShaderParameter("range", distanceFade ? Settings.DistanceFadeEnd : 0f);
            m.SetShaderParameter("near", NearRadius);
        }
        sightA.GlobalPosition = eye;
        sightB.Position = eye;
        if (variant == Variant.B) foreach (var b in blocks) if (b.Crate) b.Copy.Position = b.Rect.Position;
        if (variant == Variant.C)
        {
            var sw = Stopwatch.StartNew();
            fan.Build(eye, blocks.Select(b => b.Rect), wallTops);
            polygonMs = polygonMs * 0.95 + sw.Elapsed.TotalMilliseconds * 0.05;
        }
    }

    void Apply()
    {
        foreach (var vp in new[] { vpA, vpB, vpC })
            vp.RenderTargetUpdateMode = vp == ActiveMask ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        sightA.Enabled = variant == Variant.A;
        characterMat.SetShaderParameter("use_mask", variant == Variant.Off ? 0f : 1f);
        composite.Visible = variant != Variant.Off;
        if (ActiveMask != null)
        {
            characterMat.SetShaderParameter("los_mask", ActiveMask.GetTexture());
            compositeMat.SetShaderParameter("los_mask", ActiveMask.GetTexture());
        }
        compositeMat.SetShaderParameter("look", look);
        twilight.Color = (Settings.Twilight * Settings.TwilightSteps[twilightStep]) with { A = 1 };
        compositeMat.SetShaderParameter("twilight_level", Mathf.Max(twilight.Color.R, Mathf.Max(twilight.Color.G, twilight.Color.B)) * 0.45f);
        compositeMat.SetShaderParameter("outside_brightness", Settings.OutsideBrightness);
        compositeMat.SetShaderParameter("outside_glow", Settings.OutsideGlow);
        foreach (var l in lamps.Concat(stress)) l.Light.ShadowColor = new Color(0, 0, 0, transparentShadow ? 0 : 1);
        // Only the far faces of a wall block, so the near side and the top of the wall stay visible.
        foreach (var p in wallPolys) p.CullMode = wallTops ? OccluderPolygon2D.CullModeEnum.CounterClockwise : OccluderPolygon2D.CullModeEnum.Disabled;
        sightA.ShadowFilter = sightB.ShadowFilter = soft ? Light2D.ShadowFilterEnum.Pcf5 : Light2D.ShadowFilterEnum.None;
        markers.Visible = rules;
    }

    // ---------- Play ----------

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (!capturing) MoveRaider(dt);
        if (!frozen) foreach (var a in actors) Walk(a, dt);
        UpdateShots(dt);

        // What the host would decide: raycasts against the same wall shapes.
        var space = GetWorld2D().DirectSpaceState;
        bool Clear(Vector2 a, Vector2 b) => space.IntersectRay(PhysicsRayQueryParameters2D.Create(a, b, 1)).Count == 0;
        bool IsExposed(Vector2 p) => lamps.Concat(stress).Concat(shots.Select(s => s.Lamp)).Any(l =>
        {
            var o = l.Light.GlobalPosition;
            if (!l.Light.Enabled || o.DistanceTo(p) > l.Reach * 0.85f) return false;
            if (Mathf.Abs(Mathf.AngleDifference(l.Light.GlobalRotation, (p - o).Angle())) > l.ConeHalf) return false;
            return Clear(o, p);
        });
        raiderExposed = IsExposed(raider.Position);
        foreach (var a in actors)
        {
            var p = a.Node.Position;
            bool clear = Clear(raider.Position, p);
            a.InSight = clear && InFov(p);
            a.Exposed = IsExposed(p);
            a.SeesYou = a.Enemy && raiderExposed && clear
                && Mathf.Abs(Mathf.AngleDifference(a.Node.Rotation, (raider.Position - p).Angle())) < Mathf.DegToRad(Settings.EnemyFovDegrees / 2);
        }
    }

    bool InFov(Vector2 p)
    {
        var d = p - raider.Position;
        if (d.Length() < NearRadius) return true;
        if (distanceFade && d.Length() > Settings.DistanceFadeEnd * 0.75f) return false;
        return Mathf.Abs(Mathf.AngleDifference(raiderDot.Rotation, d.Angle())) < FovHalf;
    }

    static int Axis(Key plus, Key minus) => (Input.IsPhysicalKeyPressed(plus) ? 1 : 0) - (Input.IsPhysicalKeyPressed(minus) ? 1 : 0);

    void MoveRaider(float dt)
    {
        var dir = new Vector2(Axis(Key.D, Key.A), Axis(Key.S, Key.W)).Normalized();
        raider.Velocity = dir * (grabbed != null ? 120 : 240);
        if (grabbed != null && dir != Vector2.Zero)
        {
            var next = new Rect2(grabbed.Rect.Position + raider.Velocity * dt, grabbed.Rect.Size);
            if (blocks.Any(b => b != grabbed && b.Rect.Intersects(next))) raider.Velocity = Vector2.Zero;
            else { grabbed.Rect = next; grabbed.Node.Position = next.Position; }
        }
        raider.MoveAndSlide();

        shotCooldown -= dt;
        if (Input.IsMouseButtonPressed(MouseButton.Left) && shotCooldown <= 0 && grabbed == null && GetViewport().GuiGetHoveredControl() == null)
        {
            shotCooldown = 0.33f;
            Fire((GetGlobalMousePosition() - raider.Position).Normalized());
        }
    }

    void Fire(Vector2 dir)
    {
        var from = raider.Position;
        var hit = GetWorld2D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters2D.Create(from, from + dir * 3000, 3));
        var to = hit.Count > 0 ? (Vector2)hit["position"] - dir * 6 : from + dir * 3000;
        var l = MakeLight(190, new Color(0.6f, 0.9f, 1f), radial);
        l.Position = from; l.Energy = 1.4f;
        AddChild(l);
        shots.Add(new ShotFx { Light = l, To = to, Lamp = new Lamp { Light = l, Reach = 190 } });
    }

    void UpdateShots(float dt)
    {
        foreach (var s in shots.ToArray())
        {
            if (s.Light.Position != s.To) s.Light.Position = s.Light.Position.MoveToward(s.To, 1100 * dt);
            else if ((s.Linger -= dt) <= 0) { s.Light.QueueFree(); shots.Remove(s); }
            else s.Light.Energy = 1.4f * s.Linger / 0.5f;
        }
    }

    static void Walk(Actor a, float dt)
    {
        var to = a.Path[(a.Leg + 1) % a.Path.Length];
        if (a.Node.Position != to) a.Node.Rotation = (to - a.Node.Position).Angle();
        a.Node.Position = a.Node.Position.MoveToward(to, a.Speed * dt);
        if (a.Node.Position.DistanceTo(to) < 1) a.Leg = (a.Leg + 1) % a.Path.Length;
        if (a.Carries != null) a.Carries.Node.Position = a.Node.Position + Vector2.Right.Rotated(a.Node.Rotation) * 12;
    }

    public override void _Process(double delta)
    {
        camera.ForceUpdateScroll();
        UpdateMask();
        markers.QueueRedraw();
        var (lc, lg, mc, mg) = Times();
        hud.Text = $"{Engine.GetFramesPerSecond():0} fps    Level: CPU {lc:0.00} ms, GPU {lg:0.00} ms    Line of Sight mask: CPU {mc:0.00} ms, GPU {mg:0.00} ms\n"
            + $"WASD move   mouse aim, click fire   E switch a lamp / grab a crate   Space {(frozen ? "unfreeze" : "freeze")} everyone   H hide this\n"
            + (rules ? "Host rules: white ring = may be seen, yellow = exposed but out of Line of Sight, grey = in Darkness or Shadow. Red lines = an Enemy's field of view, bright when it sees you" : "");
    }

    (double, double, double, double) Times()
    {
        static (double, double) T(Viewport v) => v == null ? (0, 0) : (RenderingServer.ViewportGetMeasuredRenderTimeCpu(v.GetViewportRid()), RenderingServer.ViewportGetMeasuredRenderTimeGpu(v.GetViewportRid()));
        var (lc, lg) = T(GetViewport());
        var (mc, mg) = T(ActiveMask);
        return (lc, lg, mc + (variant == Variant.C ? polygonMs : 0), mg);
    }

    void BuildHud()
    {
        var layer = new CanvasLayer { Layer = 3 };
        AddChild(layer);
        hud = new Label { Position = new(12, 8), MouseFilter = Control.MouseFilterEnum.Ignore };
        hud.AddThemeFontSizeOverride("font_size", 14);
        hud.AddThemeConstantOverride("outline_size", 6);
        hud.AddThemeColorOverride("font_outline_color", Colors.Black);
        layer.AddChild(hud);
        bar = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, GrowVertical = Control.GrowDirection.Begin, MouseFilter = Control.MouseFilterEnum.Ignore };
        layer.AddChild(bar);
        void Btn(Func<string> text, Action act)
        {
            var b = new Button { FocusMode = Control.FocusModeEnum.None };
            b.AddThemeFontSizeOverride("font_size", 12);
            b.Pressed += () => { act(); RefreshBar(); };
            labels.Add(text);
            bar.AddChild(b);
        }
        Btn(() => "<", () => Cycle(-1));
        Btn(() => VariantNames[(int)variant], () => Cycle(1));
        Btn(() => ">", () => Cycle(1));
        Btn(() => $"[L] Outside: {LookNames[look]}", () => OnKey(Key.L));
        Btn(() => $"[Z] Twilight: x{Settings.TwilightSteps[twilightStep]}", () => OnKey(Key.Z));
        Btn(() => $"[V] Field of view: {(Settings.FovDegrees[fovIndex] >= 360 ? "all round" : Settings.FovDegrees[fovIndex] + "°")}", () => OnKey(Key.V));
        Btn(() => $"[F] Side fade: {SideFadeNames[sideFade]}", () => OnKey(Key.F));
        Btn(() => $"[X] Distance fade: {(distanceFade ? "on" : "off")}", () => OnKey(Key.X));
        Btn(() => $"[C] See close around you: {(nearCircle ? "yes" : "no")}", () => OnKey(Key.C));
        Btn(() => $"[B] Wall tops: {(wallTops ? "visible" : "dark")}", () => OnKey(Key.B));
        Btn(() => $"[K] Edges: {(soft ? "soft" : "hard")}", () => OnKey(Key.K));
        Btn(() => $"[T] Shadow hides: {(transparentShadow ? "yes" : "no")}", () => OnKey(Key.T));
        Btn(() => $"[M] Mask: {maskScale * 100:0}%", () => OnKey(Key.M));
        Btn(() => $"[G] Extra lamps: {stress.Count}", () => OnKey(Key.G));
        Btn(() => $"[R] Rules: {(rules ? "on" : "off")}", () => OnKey(Key.R));
        RefreshBar();
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide, Control.LayoutPresetMode.Minsize, 12);
    }

    void RefreshBar() { for (int i = 0; i < labels.Count; i++) bar.GetChild<Button>(i).Text = labels[i](); }

    void Cycle(int d) { variant = (Variant)(((int)variant + d + 4) % 4); Apply(); }

    void OnKey(Key k)
    {
        switch (k)
        {
            case Key.Left: Cycle(-1); break;
            case Key.Right: Cycle(1); break;
            case Key.L: look = (look + 1) % LookNames.Length; break;
            case Key.Z: twilightStep = (twilightStep + 1) % Settings.TwilightSteps.Length; break;
            case Key.V: fovIndex = (fovIndex + 1) % Settings.FovDegrees.Length; break;
            case Key.F: sideFade = (sideFade + 1) % Settings.SideFades.Length; break;
            case Key.X: distanceFade = !distanceFade; break;
            case Key.C: nearCircle = !nearCircle; break;
            case Key.B: wallTops = !wallTops; break;
            case Key.K: soft = !soft; break;
            case Key.T: transparentShadow = !transparentShadow; break;
            case Key.M: maskScale = maskScale == 1f ? 0.5f : maskScale == 0.5f ? 0.25f : 1f; break;
            case Key.R: rules = !rules; break;
            case Key.Space: frozen = !frozen; break;
            case Key.H: hud.Visible = !hud.Visible; bar.Visible = hud.Visible; break;
            case Key.G: Stress(stress.Count >= 60 ? 0 : stress.Count + 20); break;
            case Key.E: Interact(); break;
        }
        Apply();
        RefreshBar();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k) OnKey(k.PhysicalKeycode);
    }

    void Interact()
    {
        if (grabbed != null) { grabbed = null; return; }
        var p = raider.Position;
        grabbed = blocks.FirstOrDefault(b => b.Crate && b.Rect.Grow(24).HasPoint(p));
        if (grabbed != null) return;
        var lamp = lamps.FirstOrDefault(l => l.Switchable && l.Node.Position.DistanceTo(p) < 60);
        if (lamp != null) lamp.Light.Enabled = !lamp.Light.Enabled;
    }

    void Stress(int count)
    {
        foreach (var s in stress) s.Light.QueueFree();
        stress.Clear();
        var rng = new Random(1);
        for (int i = 0; i < count; i++)
        {
            var l = MakeLight(150, Color.FromHsv((float)rng.NextDouble(), 0.5f, 0.6f), radial);
            l.Position = raider.Position + new Vector2(rng.Next(-600, 600), rng.Next(-330, 330));
            AddChild(l);
            stress.Add(new Lamp { Light = l, Reach = 150 });
        }
    }

    // ---------- Automatic captures, for checking without a person ----------

    async Task Capture(string dir)
    {
        capturing = true; frozen = true;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        async Task Snap(string name, Vector2 at, Action set)
        {
            variant = Variant.A; look = 0; wallTops = soft = transparentShadow = true; rules = false; maskScale = 1;
            set(); raider.Position = at; Apply(); RefreshBar();
            await Frames(30);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
        }
        var door = new Vector2(800, 420);
        foreach (var v in new[] { Variant.A, Variant.B, Variant.C }) await Snap($"6-fov-{v}", door, () => { variant = v; look = 3; rules = true; });
        await Snap("7-twilight-none", door, () => { look = 3; twilightStep = 3; });
        twilightStep = 0;
        await Snap("6-fov-distance-near", door, () => { look = 3; distanceFade = nearCircle = true; });
        distanceFade = nearCircle = false;
        if (OS.GetCmdlineUserArgs().Contains("--fov-only")) { GetTree().Quit(); return; }
        foreach (bool hide in new[] { true, false }) await Snap($"5-shadow-hides-{hide}", new(1700, 620), () => { variant = Variant.C; transparentShadow = hide; rules = true; });
        foreach (var v in Enum.GetValues<Variant>()) await Snap($"1-{v}", door, () => { variant = v; rules = true; });
        for (int i = 1; i < 5; i++) { int j = i; await Snap($"2-look{i}", door, () => look = j); }
        await Snap("3-walls-dark", door, () => wallTops = false);
        await Snap("3-opaque-shadow", door, () => { transparentShadow = false; rules = true; });
        await Snap("3-mask25", door, () => maskScale = 0.25f);
        foreach (var v in new[] { Variant.A, Variant.B, Variant.C }) await Snap($"4-right-{v}", new(1700, 620), () => { variant = v; rules = true; });

        foreach (int n in new[] { 0, 20, 60 })
        {
            raider.Position = door; Stress(n);
            foreach (var v in Enum.GetValues<Variant>())
            {
                variant = v; look = 0; maskScale = 1; Apply();
                await Frames(60);
                double a = 0, b = 0, c = 0, d = 0; var sw = Stopwatch.StartNew();
                for (int i = 0; i < 300; i++)
                {
                    await Frames(1);
                    var t = Times(); a += t.Item1; b += t.Item2; c += t.Item3; d += t.Item4;
                }
                GD.Print($"BENCH extra={n} {v,-3} frame={sw.Elapsed.TotalMilliseconds / 300:0.000}ms  level cpu={a / 300:0.000} gpu={b / 300:0.000}  mask cpu={c / 300:0.000} gpu={d / 300:0.000}");
            }
        }
        GetTree().Quit();
    }

    public partial class Markers : Node2D
    {
        public Main Game;
        public override void _Draw()
        {
            foreach (var a in Game.actors)
                DrawArc(a.Node.Position, 24, 0, Mathf.Tau, 32, a.Exposed && a.InSight ? Colors.White : a.Exposed ? Colors.Yellow : new Color(0.5f, 0.5f, 0.5f, 0.6f), 2);
            foreach (var a in Game.actors.Where(a => a.Enemy))
            {
                float half = Mathf.DegToRad(Settings.EnemyFovDegrees / 2);
                var c = a.SeesYou ? Colors.Red : new Color(0.9f, 0.4f, 0.4f, 0.4f);
                foreach (float side in new[] { -half, half })
                    DrawLine(a.Node.Position, a.Node.Position + Vector2.Right.Rotated(a.Node.Rotation + side) * Settings.EnemyMarkerLength, c, 2);
            }
        }
    }
}
