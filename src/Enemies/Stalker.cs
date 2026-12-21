using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Levels;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Wanders in the Darkness, circles the Raiders it notices and Searches where it lost track of them or
/// Sensed a noise, as its <see cref="StalkerMind"/> decides. Nothing shows in Darkness, so its sound is all
/// that warns of it there.
/// </summary>
public partial class Stalker : Enemy
{
    // Reaches from the edge of the largest Light to its middle, but far less far than a Shot.
    private const float HeardWithinInTiles = 20;

    [Export] private AudioStreamPlayer2D _circlingSound = null!;

    private StalkerMind? _mind;
    private string _state = "";

    public override float FieldOfViewInDegrees => StalkerMind.FieldOfViewInDegrees;

    // Kept as text, because a Raider who leaves may be gone before the next decision.
    public override string State => _state;

    public override Vector2? Sighting => _mind?.Sighting;

    /// <summary>Whether it circles a Raider according to the host, who tells everyone so that they hear it.</summary>
    [Export] public bool IsCircling { get; private set; }

    public override void _Ready()
    {
        base._Ready();
        _circlingSound.MaxDistance = Tiles.ToPixels(HeardWithinInTiles);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        // Never cut off: it starts anew once it has ended.
        if (IsCircling && !_circlingSound.Playing)
        {
            _circlingSound.Play();
        }
    }

    public override void Sense(NoiseMade noise) => _mind?.Sense(noise);

    protected override Intent Decide(LevelOverseer levelOverseer, IReadOnlyCollection<Raider> raiders, float seconds)
    {
        _mind ??= new StalkerMind(levelOverseer, Game.Of(this).Paths!, startingSpot: Centre, Random.Shared);
        var intent = _mind.Decide(this, raiders, seconds);
        IsCircling = _mind.Noticed is not null;
        _state = Describe(_mind);
        return intent;
    }

    private static string Describe(StalkerMind mind) => mind switch
    {
        { Noticed: Node raider } => $"circling {raider.Name}",
        { Sighting: not null } => "Searching",
        _ => "wandering",
    };
}
