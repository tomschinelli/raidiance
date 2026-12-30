using System;
using System.Linq;
using Godot;

namespace Raidiance.Prototype;

/// <summary>PROTOTYPE. The choices for "How the Banelamps differ".</summary>
public enum HowBanelampsDiffer
{
    NarrowWideBetween,
    AllAlike,
    EachInItsOwnWay,
}

/// <summary>PROTOTYPE. The choices for "How one notices that a hidden Pattern fills". One hears it with each of them.</summary>
public enum HowHiddenFillShows
{
    OnlySound,

    /// <summary>One also sees its cells fill on the grid.</summary>
    CellsFill,

    /// <summary>The Enemy also glows.</summary>
    EnemyGlows,
}

/// <summary>PROTOTYPE. Each beam with numbers of its own. The last three are the Banelamps.</summary>
public enum Beam
{
    Lantern,
    Focus,
    Lines,
    Ring,
    Wedge,
}

/// <summary>PROTOTYPE. The numbers of a <see cref="Beam"/>.</summary>
public enum BeamNumber
{
    /// <summary>In degrees for a cone, else in tiles.</summary>
    Width,

    /// <summary>In tiles. For a circle, how far away from the Raider it can be.</summary>
    Reach,

    /// <summary>How far it sways to either side, in degrees.</summary>
    Shake,

    /// <summary>How fast one walks with it, as a share of the usual speed.</summary>
    Speed,
}

/// <summary>PROTOTYPE. The numbers of the fight. The first three are in seconds.</summary>
public enum FightNumber
{
    Open,
    Close,
    Fill,

    /// <summary>As a share of the usual speed.</summary>
    WalkInBeam,
}

/// <summary>PROTOTYPE. What the Light of a <see cref="Beam"/> looks like from above.</summary>
public enum BeamForm
{
    Cone,

    /// <summary>As wide at its end as at its start.</summary>
    Strip,

    /// <summary>Around the crosshair, away from the Raider.</summary>
    Circle,
}

/// <summary>
/// PROTOTYPE. All that one can adjust. The Host sets it, and it counts for everyone.
/// </summary>
/// <remarks>
/// <para>Each computer has one, and the Synchronizer below it copies <see cref="Values"/> from the Host to the others.
/// <see cref="OptionsPanel"/> shows it.</para>
/// <para>To give an option another value at the start, change <see cref="AtStart"/>.</para>
/// </remarks>
public partial class PrototypeOptions : Node
{
    // The order of all numbers: the first three choices, the Lantern, Focus, and then the Banelamps once for each
    // choice of how they differ. So one can compare the choices without losing what one has tuned. Then come the choice
    // whether the Raiders are invincible, all for the grids of the Enemies, how a Focused beam feels, the grid size, and
    // the sounds of a Ward that opens.
    private const int DifferIndex = 0;
    private const int ShapeOnFloorIndex = 1;
    private const int OwnColoursIndex = 2;
    private const int FirstBeamIndex = 3;
    private const int NumbersOfBeam = 4;
    private const int Banelamps = 3;
    private const int InvincibleIndex = FirstBeamIndex + (2 + 3 * Banelamps) * NumbersOfBeam;
    private const int HiddenFillIndex = InvincibleIndex + 1;
    private const int RoundIndex = HiddenFillIndex + 1;
    private const int FirstFightNumberIndex = RoundIndex + 1;
    private const int FightNumbers = 4;
    private const int TrembleIndex = FirstFightNumberIndex + FightNumbers;
    private const int HumVolumeIndex = TrembleIndex + 1;
    private const int GridSizeIndex = HumVolumeIndex + 1;
    private const int RevealVolumeIndex = GridSizeIndex + 1;

    private static readonly Color Violet = new(0.62f, 0.35f, 1);
    private static readonly Color[] OwnColours = [new(0.2f, 0.55f, 1), new(1, 0.22f, 0.62f), new(0.25f, 1, 0.45f)];

    /// <summary>In the order of the indexes above: width, reach, shake and speed of each beam.</summary>
    private static readonly float[] AtStart =
    [
        (float)HowBanelampsDiffer.NarrowWideBetween, 0, 0,
        /* Lantern */ 110, 18, 0, 1,
        /* Focus */ 80, 9, 5, 0.5f,
        /* Narrow, wide, between: Lines, Ring, Wedge */ 20, 12, 0, 0.5f, 80, 5, 0, 0.5f, 45, 8, 0, 0.5f,
        /* All alike */ 45, 8, 0, 0.5f, 45, 8, 0, 0.5f, 45, 8, 0, 0.5f,
        /* Each in its own way */ 0.8f, 12, 0, 0.5f, 4, 8, 0, 0.5f, 140, 4, 0, 0.5f,
        /* Invincible */ 0,
        /* Hidden fill, start again with */ (float)HowHiddenFillShows.OnlySound, (float)Round.SmallStalkersToo,
        /* In the order of FightNumber */ 2.5f, 2.5f, 3, 0.1f,
        /* Trembles by, volume of the hum */ 1.5f, 1,
        /* Grid size, volume of the reveal */ 21, 1,
    ];

    // From one Raid to the next, so that nobody has to set them again.
    private static float[] _kept = AtStart;

    private float[] _values = _kept;

    /// <summary>One of them has another value now, on this computer.</summary>
    public event Action? Changed;

    /// <summary>Only on the computer of the Host: it wants to start again with <see cref="Round"/>.</summary>
    public event Action? RoundChosen;

    /// <summary>All of them, for the Synchronizer.</summary>
    [Export]
    public float[] Values
    {
        get => _values;
        set
        {
            if (!value.SequenceEqual(_values))
            {
                _values = _kept = value;
                Changed?.Invoke();
            }
        }
    }

    /// <summary>Whether the player at this computer sets them, who is the Host.</summary>
    public bool IsSetHere { get; private set; }

    public HowBanelampsDiffer Differ => (HowBanelampsDiffer)_values[DifferIndex];

    public bool ShowsShapeOnFloor => _values[ShapeOnFloorIndex] > 0;

    public bool HasOwnColours => _values[OwnColoursIndex] > 0;

    /// <summary>Whether a Strike takes no Health.</summary>
    public bool AreRaidersInvincible => _values[InvincibleIndex] > 0;

    public HowHiddenFillShows HiddenFill => (HowHiddenFillShows)_values[HiddenFillIndex];

    /// <summary>With which Enemies the Raid started last.</summary>
    public Round Round => (Round)_values[RoundIndex];

    /// <summary>How long a Focused beam takes to open a whole Ward.</summary>
    public float SecondsToOpen => Get(FightNumber.Open);

    /// <summary>How long an open Ward takes to close again.</summary>
    public float SecondsToClose => Get(FightNumber.Close);

    /// <summary>How long a Banelamp takes to fill a whole Pattern.</summary>
    public float SecondsToFill => Get(FightNumber.Fill);

    /// <summary>How fast an Enemy walks in a Focused beam, as a share of its usual speed.</summary>
    public float SpeedShareInBeam => Get(FightNumber.WalkInBeam);

    /// <summary>How far the picture of an Enemy trembles to each side in a Focused beam. With 0, it does not.</summary>
    public float TremblesByPixels => _values[TrembleIndex];

    /// <summary>How loud a Focused beam hums, as a share of its usual volume. With 0, it does not.</summary>
    public float HumVolume => _values[HumVolumeIndex];

    /// <summary>How many cells each grid has on each side. One of <see cref="BanelampShapes.GridSizes"/>.</summary>
    public int GridSize => (int)_values[GridSizeIndex];

    /// <summary>How loud it sounds when a Ward opens, as a share of the usual volume. With 0, it is silent.</summary>
    public float RevealVolume => _values[RevealVolumeIndex];

    // Only asked here: once the connection to the host has ended, this computer takes the host's id.
    public override void _EnterTree() => IsSetHere = Multiplayer.IsServer();

    public static Beam BeamOf(BanelampKind kind) => Beam.Lines + (int)kind;

    /// <summary>Nothing while nothing shines.</summary>
    public static Beam? BeamOf(Shining shining, BanelampKind? banelamp) => (shining, banelamp) switch
    {
        (Shining.Lantern, _) => Beam.Lantern,
        (Shining.Focus, _) => Beam.Focus,
        (Shining.Banelamp, { } kind) => BeamOf(kind),
        _ => null,
    };

    public float Get(Beam beam, BeamNumber number) => _values[IndexOf(beam, number)];

    public float Get(FightNumber number) => _values[FirstFightNumberIndex + (int)number];

    public BeamForm FormOf(Beam beam) => (Differ, beam) switch
    {
        (HowBanelampsDiffer.EachInItsOwnWay, Beam.Lines) => BeamForm.Strip,
        (HowBanelampsDiffer.EachInItsOwnWay, Beam.Ring) => BeamForm.Circle,
        _ => BeamForm.Cone,
    };

    public Color ColourOf(BanelampKind kind) => HasOwnColours ? OwnColours[(int)kind] : Violet;

    public void ChooseDiffer(HowBanelampsDiffer choice) => SetIfHost(DifferIndex, (float)choice);

    public void ChooseShapeOnFloor(bool shows) => SetIfHost(ShapeOnFloorIndex, shows ? 1 : 0);

    public void ChooseOwnColours(bool hasOwn) => SetIfHost(OwnColoursIndex, hasOwn ? 1 : 0);

    public void ChooseInvincibleRaiders(bool areInvincible) => SetIfHost(InvincibleIndex, areInvincible ? 1 : 0);

    public void ChooseHiddenFill(HowHiddenFillShows choice) => SetIfHost(HiddenFillIndex, (float)choice);

    public void SetTremble(float pixels) => SetIfHost(TrembleIndex, pixels);

    public void SetHumVolume(float share) => SetIfHost(HumVolumeIndex, share);

    public void SetRevealVolume(float share) => SetIfHost(RevealVolumeIndex, share);

    /// <summary>All grids start anew with it.</summary>
    public void ChooseGridSize(int size) => SetIfHost(GridSizeIndex, size);

    /// <summary>Also starts again if it is the same choice as before.</summary>
    public void StartAgainWith(Round round)
    {
        SetIfHost(RoundIndex, (float)round);
        if (IsSetHere)
        {
            RoundChosen?.Invoke();
        }
    }

    public void Set(FightNumber number, float value) => SetIfHost(FirstFightNumberIndex + (int)number, value);

    public void Set(Beam beam, BeamNumber number, float value) => SetIfHost(IndexOf(beam, number), value);

    // --- Helpers ---

    private int IndexOf(Beam beam, BeamNumber number)
    {
        var isBanelamp = beam >= Beam.Lines;
        var row = isBanelamp ? (int)beam + (int)Differ * Banelamps : (int)beam;
        return FirstBeamIndex + row * NumbersOfBeam + (int)number;
    }

    private void SetIfHost(int index, float value)
    {
        if (IsSetHere)
        {
            float[] changed = [.. _values];
            changed[index] = value;
            Values = changed;
        }
    }
}
