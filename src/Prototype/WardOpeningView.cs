using Godot;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. What every player hears at an Enemy while a Focused beam opens its Ward: ticks that rise while the cells
/// settle, and one dull sound when all of it is open. At that moment, its grid also lights up for a short time.
/// </summary>
/// <remarks>
/// Each computer works it out from the <see cref="Ward"/>, so no message is sent. <see cref="AimedEnemyHud"/> draws the
/// glow.
/// </remarks>
public partial class WardOpeningView : Node2D
{
    // The same number for each grid size, because one tick for each of 441 cells would be a buzz.
    private const int Ticks = 18;

    // Above 1, the ticks come faster and faster.
    private const float TicksSpeedUp = 1.4f;
    private const float LeastSecondsBetweenTicks = 0.035f;

    // How much higher the last tick is than the first one.
    private const float PitchRise = 0.5f;
    private const float LoudnessOfFirstTick = 0.55f;

    // So much of the Ward must close before it can light up again.
    private const float LightsUpAgainBelow = 0.6f;
    private const float SecondsOfGlow = 0.55f;
    private const float BrightestGlow = 0.6f;

    private readonly PrototypeSound _settles = new("Settles", "gen_cell_settles", -13) { MaxPolyphony = 4 };
    private readonly PrototypeSound _isOpen = new("IsOpen", "gen_ward_open", -9);

    // Nothing until this computer knows the Enemy. What was open before then makes no sound.
    private int? _ticksDone;
    private bool _wasOpen;
    private float _secondsSinceTick;
    private float _secondsOfGlowLeft;

    /// <summary>How brightly the whole grid lights up now, from 0 to 1.</summary>
    public float Glow => BrightestGlow * Mathf.Sin(Mathf.Pi * _secondsOfGlowLeft / SecondsOfGlow);

    /// <summary>For the checks: how often it has ticked.</summary>
    public int TicksHeard { get; private set; }

    /// <summary>For the checks: how often it has lit up.</summary>
    public int TimesOpened { get; private set; }

    public override void _Ready()
    {
        AddChild(_settles);
        AddChild(_isOpen);
    }

    /// <summary>For each frame.</summary>
    public void Show(Ward ward, bool isDead, PrototypeOptions options, float seconds)
    {
        _secondsOfGlowLeft = Mathf.Max(0, _secondsOfGlowLeft - seconds);
        _secondsSinceTick += seconds;
        var ticksNow = Mathf.FloorToInt(Ticks * Mathf.Pow(ward.SettledShare, TicksSpeedUp));
        if (_ticksDone is not { } ticksDone)
        {
            (_ticksDone, _wasOpen) = (ticksNow, ward.OpenShare >= 1);
            return;
        }

        if (isDead)
        {
            return;
        }

        _ticksDone = ticksNow;
        if (ticksNow > ticksDone && _secondsSinceTick >= LeastSecondsBetweenTicks)
        {
            Tick(ward.SettledShare, options.RevealVolume);
        }

        LightUpIfOpened(ward, options.RevealVolume);
    }

    // --- Helpers ---

    private void Tick(float settledShare, float volume)
    {
        TicksHeard++;
        _secondsSinceTick = 0;
        _settles.PitchScale = 1 + PitchRise * settledShare;
        _settles.PlayOnce(volume * Mathf.Lerp(LoudnessOfFirstTick, 1, settledShare));
    }

    private void LightUpIfOpened(Ward ward, float volume)
    {
        if (_wasOpen)
        {
            _wasOpen = ward.OpenShare >= LightsUpAgainBelow;
        }
        else if (ward.OpenShare >= 1)
        {
            TimesOpened++;
            _wasOpen = true;
            _secondsOfGlowLeft = SecondsOfGlow;
            _isOpen.PlayOnce(volume);
        }
    }
}
