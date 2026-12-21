using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>Wanders in the Darkness and comes for the Raiders it notices, as its <see cref="StalkerMind"/> decides.</summary>
public partial class Stalker : Enemy
{
    private StalkerMind? _mind;
    private string _state = "";

    public override float FieldOfViewInDegrees => StalkerMind.FieldOfViewInDegrees;

    // Kept as text, because a Raider who leaves may be gone before the next decision.
    public override string State => _state;

    protected override Intent Decide(LevelOverseer levelOverseer, IReadOnlyCollection<Raider> raiders, float seconds)
    {
        _mind ??= new StalkerMind(levelOverseer, startingSpot: Centre, Random.Shared);
        var intent = _mind.Decide(this, raiders, seconds);
        _state = _mind.Noticed is Node raider ? $"noticed {raider.Name}" : "wandering";
        return intent;
    }
}
