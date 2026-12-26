using Godot;
using Raidiance.Enemies;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerTurnsTests
{
    private const float Tick = StalkerWalk.Tick;

    private readonly TestSurroundings _surroundings = new();
    private readonly TestCharacter _raider = new() { Centre = Vector2.Zero };

    [Fact]
    public void With_three_Stalkers_around_one_Raider_only_one_attacks_at_a_time_and_each_gets_a_turn()
    {
        var pack = Pack(new StalkerStrikeTurns());

        var attackers = Watch(pack, seconds: 30);

        Assert.All(attackers, attacking => Assert.True(attacking.Count <= 1));
        Assert.Equal(3, attackers.SelectMany(attacking => attacking).Distinct().Count());
    }

    [Fact]
    public void Without_the_rule_they_attack_at_the_same_time()
    {
        var pack = Pack(new StalkerStrikeTurns(isOneAtATime: false));

        var attackers = Watch(pack, seconds: 30);

        Assert.Contains(attackers, attacking => attacking.Count > 1);
    }

    [Fact]
    public void A_Stalker_that_is_interrupted_frees_the_turn_for_the_others()
    {
        var pack = PackWhoseFirstWindsUp();

        pack[0].Mind.Stagger(pack[0].Body, _raider);

        var attackers = Watch(pack, seconds: 10);
        Assert.Contains(attackers, attacking => attacking.Count > 0 && !attacking.Contains(pack[0]));
    }

    [Fact]
    public void A_Stalker_that_is_gone_frees_the_turn_for_the_others()
    {
        var pack = PackWhoseFirstWindsUp();

        pack[0].Mind.Leave();

        var attackers = Watch([pack[1], pack[2]], seconds: 10);
        Assert.Contains(attackers, attacking => attacking.Count > 0);
    }

    private sealed class Member(StalkerMind mind, TestCharacter body)
    {
        public StalkerMind Mind { get; } = mind;
        public TestCharacter Body { get; set; } = body;
    }

    private List<Member> Pack(StalkerStrikeTurns turns) =>
    [
        .. Enumerable.Range(0, 3).Select(index =>
        {
            var at = Vector2.Right.Rotated(index * Mathf.Tau / 3) * Tiles.ToPixels(3);
            var mind = new StalkerMind(
                new LevelOverseer(_surroundings), new Paths(_surroundings), startingSpot: at, new Random(index + 1), turns, new TestStalkerNumbers());
            return new Member(mind, TestCharacter.Stalker() with { Centre = at });
        }),
    ];

    /// <summary>The others have not moved yet, so that it has the turn.</summary>
    private List<Member> PackWhoseFirstWindsUp()
    {
        var pack = Pack(new StalkerStrikeTurns());
        while (pack[0].Mind.Activity is not StalkerActivity.WindingUp)
        {
            Step([pack[0]]);
        }

        return pack;
    }

    /// <summary>Who is winding up or lunging, after each tick.</summary>
    private List<List<Member>> Watch(List<Member> pack, float seconds)
    {
        List<List<Member>> attackers = [];
        for (var passed = 0f; passed < seconds; passed += Tick)
        {
            Step(pack);
            attackers.Add([.. pack.Where(member => member.Mind.Activity is StalkerActivity.WindingUp or StalkerActivity.Lunging)]);
        }

        return attackers;
    }

    private void Step(List<Member> pack)
    {
        foreach (var member in pack)
        {
            member.Body = member.Mind.Walk(member.Body, Tick, [_raider])[^1];
        }
    }
}
