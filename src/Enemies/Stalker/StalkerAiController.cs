using System;
using Godot;
using Raidiance.Prototype;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Steers a <see cref="Stalker"/>, as a player steers their Raider. It decides what the Stalker wants to do next, Senses
/// noises and makes the Stalker growl before a Strike.
/// </summary>
/// <remarks>
/// <para>Only the computer of the Host has it. On the other computers, nothing steers a Stalker: it shows what the Host
/// sends.</para>
/// <para><see cref="StalkerMind"/> has the rules of the behavior. This class gives them what is in the Level.
/// <see cref="StalkerHost"/> asks this class in each tick, and does what the Stalker wants.</para>
/// </remarks>
public sealed class StalkerAiController(Stalker stalker, WardHost ward)
{
    private readonly Game _game = Game.Of(stalker);
    private readonly Vector2 _startingSpot = stalker.Centre;
    private StalkerMind? _mind;
    // Remembered, because Godot makes a new object with a finalizer each time it is asked for a name.
    private (ICharacter? Raider, string Name) _noticed = (null, "");

    // Kept as text, because a Raider who leaves may be gone before the next decision.
    /// <summary>What the Stalker is doing, in a few words for the debug view.</summary>
    public string State { get; private set; } = "";

    /// <inheritdoc cref="StalkerMemory.Sighting"/>
    public Vector2? Sighting => _mind?.Sighting;

    /// <inheritdoc cref="StalkerMind.Struck"/>
    public Raider? Struck => _mind?.Struck as Raider;

    // Made when first needed, because the Level is ready before the Game has its rules.
    private StalkerMind Mind => _mind ??= MakeMind(_game.Host!);

    /// <summary>For the <see cref="StalkerHost"/> to call in each physics tick.</summary>
    public Intent Decide(float seconds)
    {
        // PROTOTYPE
        Mind.SpeedShare = ward.SpeedShare;
        Mind.IsHeld = ward.IsHeld;
        Mind.Provoke(ward.BanelitBy);
        if (ward.FocusedBy.Count > 0)
        {
            Mind.NoticeFocus(ward.FocusedBy[0]);
        }

        var before = Mind.Activity;
        var intent = Mind.Decide(stalker, Raider.All.Members(stalker.GetTree()), seconds);
        stalker.IsCircling = Mind.Activity is StalkerActivity.Circling;
        GrowlOrStopIfChanged(before, Mind.Activity);
        State = Describe(Mind);
        return intent;
    }

    public void Sense(NoiseMade noise) => _mind?.Sense(noise);

    /// <inheritdoc cref="StalkerMind.Stagger"/>
    public void Stagger(ICharacter attacker) => Mind.Stagger(stalker, attacker);

    /// <inheritdoc cref="StalkerMind.Leave"/>
    public void Leave() => _mind?.Leave();

    // --- Helpers ---

    private StalkerMind MakeMind(GameHost rules) => new(
        _game.LevelOverseer, rules.Paths, _startingSpot, Random.Shared, rules.StalkerStrikeTurns, numbers: stalker);

    private void GrowlOrStopIfChanged(StalkerActivity before, StalkerActivity now)
    {
        if (now is StalkerActivity.WindingUp && before is not StalkerActivity.WindingUp)
        {
            stalker.HostTellsToGrowl();
        }
        else if (before is StalkerActivity.WindingUp && now is not (StalkerActivity.WindingUp or StalkerActivity.Lunging))
        {
            stalker.HostTellsToStopGrowling();
        }
    }

    // The checks that run the game read these words.
    private string Describe(StalkerMind mind) => mind.Activity switch
    {
        StalkerActivity.Staggered => "staggered",
        StalkerActivity.Retreating => "retreating",
        StalkerActivity.WindingUp => "winding up",
        StalkerActivity.Lunging => "lunging",
        StalkerActivity.Approaching => $"approaching {NameOf(mind.Noticed!)}",
        StalkerActivity.Circling => $"circling {NameOf(mind.Noticed!)}",
        StalkerActivity.Chasing => $"chasing {NameOf(mind.Noticed!)}",
        StalkerActivity.Searching => "Searching",
        _ => "wandering",
    };

    private string NameOf(ICharacter raider)
    {
        if (raider != _noticed.Raider)
        {
            _noticed = (raider, ((Node)raider).Name.ToString());
        }

        return _noticed.Name;
    }
}
