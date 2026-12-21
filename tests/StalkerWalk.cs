using Godot;
using Raidiance.Enemies;
using Raidiance.Sight;

namespace Raidiance.Tests;

internal static class StalkerWalk
{
    public const float Tick = 1 / 60f;

    /// <summary>The Stalker after each tick of doing what its mind decides.</summary>
    /// <param name="move">Where a step from one spot gets it, or nothing if nothing holds it up.</param>
    public static List<TestCharacter> Walk(
        this StalkerMind mind, TestCharacter stalker, float seconds, ICharacter[] raiders, Func<Vector2, Vector2, Vector2>? move = null)
    {
        List<TestCharacter> walked = [];
        for (var tick = 0; tick < Mathf.RoundToInt(seconds / Tick); tick++)
        {
            var intent = mind.Decide(stalker, raiders, Tick);
            var step = intent.Velocity * Tick;
            stalker = stalker with { Centre = move?.Invoke(stalker.Centre, step) ?? stalker.Centre + step, Aim = intent.Aim };
            walked.Add(stalker);
        }

        return walked;
    }
}
