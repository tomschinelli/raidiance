using System;
using System.Threading.Tasks;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. One Light of a Raider: the wide Lantern, its Focused beam, the Banelight or the glow around the Raider.
/// </summary>
/// <remarks>
/// <para>For the rules it is where the Host has the Raider, not where a computer draws them.
/// <see cref="PlaceForRules"/> tells it that place. The node itself is where the player sees it.</para>
/// <para>Enemies ignore Banelight when they pick where to go, as they ignore the brief Light of a Weapon.</para>
/// </remarks>
public partial class LampLight : PointLight2D, ILightSource
{
    // As few as still look good, because the game stands still while it makes a texture: for every Raider at the start of
    // a Raid, and again and again while someone moves a slider.
    private const float TexelsPerTile = 16;
    private const float TexelsPerTileIfSoft = 8;
    private const int MostTexels = 512;

    // How far the sides of a strip and the edge of a circle fade.
    private const float SoftnessInTiles = 0.3f;

    private readonly bool _isBanelight;
    private readonly float _sideSoftness;
    private readonly bool _fadesEarly;

    private (BeamForm Form, float Width, float Reach)? _fitted;
    // How far to the side a cone gets for each step ahead.
    private float _sideways;
    private Vector2 _centre;
    private float _facing;

    /// <param name="sideSoftness">Which share of the way from the side of a cone to its middle fades, from 0 to 1.</param>
    /// <param name="fadesEarly">
    /// With the distance, as a placed Light Source does. The others stay strong for longer, so that one sees where they end.
    /// </param>
    public LampLight(
        string name, Color colour, float energy, float sideSoftness, bool fadesEarly = false, bool isBanelight = false)
    {
        Name = name;
        Color = colour;
        Energy = energy;
        _sideSoftness = sideSoftness;
        _fadesEarly = fadesEarly;
        _isBanelight = isBanelight;
        Enabled = false;
        ShadowEnabled = true;
        ShadowColor = new Color(0, 0, 0, 0);
        ShadowFilter = ShadowFilterEnum.Pcf5;
        ShadowFilterSmooth = 1.5f;
    }

    /// <summary>From its centre. For a circle, that is its radius.</summary>
    public float ReachInTiles => _fitted switch
    {
        null => 0,
        { Form: BeamForm.Circle, Width: var width } => width / 2,
        { Reach: var reach } => reach,
    };

    public BeamForm Form => _fitted?.Form ?? BeamForm.Cone;

    /// <summary>In degrees for a cone, else in tiles.</summary>
    public float Width => _fitted?.Width ?? 0;

    public Vector2 Centre => _centre;

    /// <summary>Of a strip, only the direction counts.</summary>
    public Spread Spread => Form is BeamForm.Cone ? new Spread(_facing, Width) : new Spread(_facing, 360);

    public float HurtRadiusInTiles => 0;

    public float HurtPerSecondAtCentre => 0;

    public bool IsBrief => _isBanelight;

    public bool MovesAllTheTime => true;

    /// <summary>Whether it only gives the Raider away, and does nothing to an Enemy.</summary>
    public bool IsOnlyGlow { get; init; }

    /// <summary>Whether it shines, on the screen and for the rules.</summary>
    public bool IsOn
    {
        get => Enabled;
        set
        {
            if (value == Enabled)
            {
                return;
            }

            Enabled = value;
            if (value)
            {
                ILightSource.AllOn.Add(this);
            }
            else
            {
                ILightSource.AllOn.Remove(this);
            }
        }
    }

    public bool Covers(Vector2 offset)
    {
        var reach = Tiles.ToPixels(ReachInTiles);
        if (Form is not BeamForm.Strip)
        {
            return offset.Length() <= reach && Spread.Covers(offset);
        }

        var ahead = offset.Rotated(-_facing);
        return ahead.X >= 0 && ahead.X <= reach && Mathf.Abs(ahead.Y) <= Tiles.ToPixels(Width) / 2;
    }

    public void PlaceForRules(Vector2 centre, float facing) => (_centre, _facing) = (centre, facing);

    /// <summary>For each frame: cheap as long as nothing changes.</summary>
    public void FitTo(BeamForm form, float width, float reach)
    {
        if (_fitted == (form, width, reach))
        {
            return;
        }

        _fitted = (form, width, reach);
        _sideways = Mathf.Tan(Mathf.DegToRad(width / 2));
        var texels = Mathf.CeilToInt(2 * ReachInTiles * (_isBanelight ? TexelsPerTile : TexelsPerTileIfSoft));
        // At once, because a slider makes many of them.
        using var old = Texture;
        Texture = NewTexture(StrengthAt, Mathf.Min(texels, MostTexels));
        TextureScale = 2 * Tiles.ToPixels(ReachInTiles) / Texture.GetWidth();
    }

    /// <summary>A white picture that is as strong as asked at each spot, which goes from -1 to 1 on both axes.</summary>
    public static ImageTexture NewTexture(Func<Vector2, float> strengthAt, int size)
    {
        var pixels = new byte[size * size * 4];
        // Many rows at a time.
        Parallel.For(0, size, y =>
        {
            for (var x = 0; x < size; x++)
            {
                var spot = new Vector2(x + 0.5f, y + 0.5f) * 2 / size - Vector2.One;
                var at = (y * size + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = byte.MaxValue;
                pixels[at + 3] = (byte)(Mathf.Clamp(strengthAt(spot), 0, 1) * byte.MaxValue);
            }
        });

        using var image = Image.CreateFromData(size, size, useMipmaps: false, Image.Format.Rgba8, pixels);
        return ImageTexture.CreateFromImage(image);
    }

    // --- Helpers ---

    /// <summary>At a spot of its texture, where the edge of the reach is at 1.</summary>
    private float StrengthAt(Vector2 spot)
    {
        // Most of the texture lies beside the cone, and this is the quickest way to tell.
        if (Form is BeamForm.Cone && Width < 180 && Mathf.Abs(spot.Y) > spot.X * _sideways)
        {
            return 0;
        }

        var away = spot.Length();
        if (away >= 1)
        {
            return 0;
        }

        var softness = SoftnessInTiles / ReachInTiles;
        return Form switch
        {
            BeamForm.Circle => Mathf.SmoothStep(0, 1, (1 - away) / softness),
            BeamForm.Strip => spot.X < 0
                ? 0
                : FallOff(spot.X) * Mathf.SmoothStep(0, 1, (Width / 2 / ReachInTiles - Mathf.Abs(spot.Y)) / softness * 2),
            _ => FallOff(away) * SideFade(Mathf.Abs(spot.Angle())),
        };
    }

    private float FallOff(float away) => _fadesEarly ? Mathf.Pow(1 - away * away, 1.3f) : 1 - Mathf.Pow(away, 4);

    private float SideFade(float offMiddle)
    {
        var half = Mathf.DegToRad(Width / 2);
        return half >= Mathf.Pi ? 1 : Mathf.SmoothStep(0, _sideSoftness, 1 - offMiddle / half);
    }
}
