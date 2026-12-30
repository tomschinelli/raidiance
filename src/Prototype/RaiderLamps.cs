using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. The Lights of one Raider, as each computer has them: the Lantern, its Focused beam, the Banelight, the
/// glow around the Raider that gives them away, and the hum while they Focus.
/// </summary>
/// <remarks>
/// <para>Every Raider has their own, below their own node. So nothing here asks which Raider belongs to the player at
/// this computer.</para>
/// <para>The controller of the Raider calls <see cref="Show"/> in each frame. For the Raider of this player it brings
/// what they press now, and for a friend what the Host tells.</para>
/// </remarks>
public partial class RaiderLamps : Node2D
{
    private const float GlowReachInTiles = 1;
    private const float GlowEnergy = 0.7f;

    // Light adds up. With more than this, the floor burns out where two of them meet.
    private const float LanternEnergy = 1.2f;
    private const float FocusEnergy = 1.6f;
    private const float BanelightEnergy = 1.7f;
    private const float ShapeEnergy = 1.6f;

    // Of the side of a cone. A Banelamp is crisp, so that one sees how wide it is. The others are softer, but not more
    // than this, because the whole width counts as lit for the rules.
    private const float LanternSoftness = 0.4f;
    private const float FocusSoftness = 0.5f;
    private const float BanelampSoftness = 0.25f;

    // So that a circle of Light at a wall lights the floor in front of it.
    private const float InFrontOfWallInPixels = 4;

    // How the shape lies in the beam: how far out in a cone, and how large. If it were smaller, one could not read it.
    private const float ShapeOutInCone = 0.62f;
    private const float SmallestShapeInTiles = 1.25f;
    private const float LargestShapeInTiles = 3.5f;
    private const float LargestShapeInStripInTiles = 2.5f;

    // How much of the width of the beam it fills, and how much of its length.
    private const float ShapeFills = 0.8f;
    private const float ShapeFillsLength = 0.5f;
    private const int PixelsPerCellOfShape = 8;
    private const float HumDecibels = -14;

    // Warm like fire, and the beam a little lighter.
    private static readonly Color LanternColour = new(1, 0.68f, 0.38f);
    private static readonly Color FocusColour = new(1, 0.75f, 0.47f);

    [Export] private Raider _raider = null!;
    [Export] private BanelampPicture _pictureInHands = null!;

    private readonly LampLight _lantern = new("Lantern", LanternColour, LanternEnergy, LanternSoftness, fadesEarly: true);
    private readonly LampLight _focus = new("Focus", FocusColour, FocusEnergy, FocusSoftness);
    private readonly LampLight _banelight = new("Banelight", Colors.White, BanelightEnergy, BanelampSoftness, isBanelight: true);
    private readonly LampLight _glow = new("Glow", LanternColour, GlowEnergy, sideSoftness: 1, fadesEarly: true) { IsOnlyGlow = true };

    // Only a picture: it exposes no one.
    private readonly PointLight2D _shapeOnFloor = new()
    {
        Name = "ShapeOnFloor",
        Enabled = false,
        Energy = ShapeEnergy,
        ShadowEnabled = true,
        ShadowColor = new Color(0, 0, 0, 0),
    };
    // Everyone hears it at the Raider.
    private readonly PrototypeSound _hum = new("Hum", "gen_focus", HumDecibels);
    private readonly RayCast2D _toWall = new() { Name = "ToWall", Enabled = false, CollisionMask = (uint)PhysicsLayers.CastsShadow };

    private PrototypeOptions _options = null!;
    private (BanelampKind Kind, int Mode, int GridSize)? _drawnShape;

    /// <summary>The Focused beam. Whether it shines is up to <see cref="Raider.Shining"/>.</summary>
    public LampLight Focus => _focus;

    /// <summary>The same for the Light of the Banelamp.</summary>
    public LampLight Banelight => _banelight;

    public override void _Ready()
    {
        _options = Game.Of(this).Options;
        foreach (var child in new Node[] { _lantern, _focus, _banelight, _glow, _shapeOnFloor, _hum, _toWall })
        {
            AddChild(child);
        }

        _glow.FitTo(BeamForm.Cone, width: 360, GlowReachInTiles);
    }

    // After the Raider has moved in this tick, because Godot runs a parent first.
    public override void _PhysicsProcess(double delta)
    {
        var facing = _raider.Aim + _raider.Shake;
        foreach (var light in (LampLight[])[_lantern, _focus, _glow])
        {
            light.PlaceForRules(_raider.Centre, facing);
        }

        _banelight.PlaceForRules(_raider.Centre + ToBanelight(_raider.Centre, facing, _raider.CrosshairDistance), facing);
    }

    /// <summary>For each frame, once the figure of the Raider is in its place.</summary>
    public void Show(LampState state)
    {
        GlobalPosition = _raider.ShownPosition;
        var facing = _raider.ShownAim + state.Shake;
        ShowLantern(state.Shining, facing);
        ShowBanelight(state, facing);
        _hum.PlayWhile(_focus.IsOn, (float)GetProcessDeltaTime(), _options.HumVolume);
        _glow.IsOn = state.Shining is not Shining.Nothing;
        _glow.Color = state.Shining is Shining.Banelamp ? _banelight.Color : LanternColour;
        _pictureInHands.Visible = state.Banelamp is not null && _raider.CanAttack;
    }

    // --- Helpers ---

    private void ShowLantern(Shining shining, float facing)
    {
        FitCone(_lantern, Beam.Lantern);
        FitCone(_focus, Beam.Focus);
        _lantern.IsOn = shining is Shining.Lantern;
        _focus.IsOn = shining is Shining.Focus;
        _lantern.Rotation = _focus.Rotation = facing;
    }

    private void FitCone(LampLight light, Beam beam) =>
        light.FitTo(BeamForm.Cone, _options.Get(beam, BeamNumber.Width), _options.Get(beam, BeamNumber.Reach));

    private void ShowBanelight(LampState state, float facing)
    {
        // Who has which one can arrive a little later than what shines.
        _banelight.IsOn = state is { Shining: Shining.Banelamp, Banelamp: not null };
        _shapeOnFloor.Enabled = _banelight.IsOn && _options.ShowsShapeOnFloor;
        if (state.Banelamp is not { } kind)
        {
            return;
        }

        // Also while it is off, so that the first press of the button finds its Light ready.
        var beam = PrototypeOptions.BeamOf(kind);
        _banelight.FitTo(_options.FormOf(beam), _options.Get(beam, BeamNumber.Width), _options.Get(beam, BeamNumber.Reach));
        _banelight.Color = _options.ColourOf(kind);
        _banelight.Rotation = facing;
        _banelight.Position = ToBanelight(GlobalPosition, facing, state.CrosshairDistance);
        _pictureInHands.ShowKind(kind, _banelight.Color);
        if (_shapeOnFloor.Enabled)
        {
            ShowShapeOnFloor(kind, state.Mode, facing);
        }
    }

    /// <summary>
    /// From the Raider to where the Banelight comes from. That is the Raider, unless it is a circle around the crosshair.
    /// </summary>
    private Vector2 ToBanelight(Vector2 from, float facing, float crosshairDistance)
    {
        if (_banelight.Form is not BeamForm.Circle)
        {
            return Vector2.Zero;
        }

        var furthest = Tiles.ToPixels(_options.Get(Beam.Ring, BeamNumber.Reach));
        return Vector2.FromAngle(facing) * UntilWall(from, facing, Mathf.Min(crosshairDistance, furthest));
    }

    /// <summary>In pixels, up to this many.</summary>
    private float UntilWall(Vector2 from, float facing, float atMost)
    {
        _toWall.GlobalPosition = from;
        _toWall.TargetPosition = Vector2.FromAngle(facing) * atMost;
        _toWall.ForceRaycastUpdate();
        return _toWall.IsColliding()
            ? Mathf.Max(0, from.DistanceTo(_toWall.GetCollisionPoint()) - InFrontOfWallInPixels)
            : atMost;
    }

    // Upright, as on the grid of an Enemy, whichever way the beam goes. Turned with it, one Mode would look like another.
    private void ShowShapeOnFloor(BanelampKind kind, int mode, float facing)
    {
        var shape = (kind, mode, _options.GridSize);
        if (_drawnShape != shape)
        {
            _drawnShape = shape;
            using var old = _shapeOnFloor.Texture;
            _shapeOnFloor.Texture = DrawShape(kind, mode, _options.GridSize);
        }

        var (outInTiles, sideInTiles) = PlaceOfShape();
        var (distance, side) = (Tiles.ToPixels(outInTiles), Tiles.ToPixels(sideInTiles));
        // In front of a wall it lies closer.
        var free = UntilWall(GlobalPosition, facing, distance + side / 2) - side / 2;
        _shapeOnFloor.Position = _banelight.Position + Vector2.FromAngle(facing) * Mathf.Max(0, Mathf.Min(distance, free));
        _shapeOnFloor.TextureScale = side / _shapeOnFloor.Texture.GetWidth();
        _shapeOnFloor.Color = _banelight.Color.Lerp(Colors.White, 0.5f);
    }

    /// <summary>How far out from where the Banelight comes from, and how large, both in tiles.</summary>
    private (float Out, float Side) PlaceOfShape()
    {
        if (_banelight.Form is BeamForm.Circle)
        {
            return (0, _banelight.Width / Mathf.Sqrt2);
        }

        // A wall cuts the beam short, and the shape gets smaller with it. Or it would lie on top of the Raider.
        var furthest = Tiles.ToPixels(_banelight.ReachInTiles);
        var reach = UntilWall(GlobalPosition, _banelight.Rotation, furthest) / Tiles.PixelsPerTile;
        var fitsLength = reach * ShapeFillsLength;
        if (_banelight.Form is BeamForm.Strip)
        {
            var side = Mathf.Clamp(fitsLength, SmallestShapeInTiles, LargestShapeInStripInTiles);
            return (reach - side / 2, side);
        }

        var half = Mathf.DegToRad(Mathf.Min(_banelight.Width, 120) / 2);
        var fitsWidth = 2 * reach * ShapeOutInCone * Mathf.Tan(half) * ShapeFills;
        return (reach * ShapeOutInCone,
            Mathf.Clamp(Mathf.Min(fitsWidth, fitsLength), SmallestShapeInTiles, LargestShapeInTiles));
    }

    private static ImageTexture DrawShape(BanelampKind kind, int mode, int gridSize)
    {
        var isInShape = new bool[gridSize, gridSize];
        foreach (var cell in BanelampShapes.CellsOf(kind, mode, gridSize))
        {
            isInShape[cell.X, cell.Y] = true;
        }

        return LampLight.NewTexture(spot =>
        {
            // One cell of dark around it, because the edge of a Light's texture smears.
            var place = (spot + Vector2.One) / 2 * (gridSize + 2) - Vector2.One;
            var cell = (Vector2I)place.Floor();
            var isOnGrid = cell.X >= 0 && cell.X < gridSize && cell.Y >= 0 && cell.Y < gridSize;
            return isOnGrid && isInShape[cell.X, cell.Y] ? 1 : 0;
        }, (gridSize + 2) * PixelsPerCellOfShape);
    }
}
