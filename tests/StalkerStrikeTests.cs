using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerStrikeTests
{
    private const float Tick = StalkerWalk.Tick;
    private const float Touching = 28;
    private const float BodyWidth = 28;

    private static readonly TestStalkerNumbers Numbers = new()
    {
        ShortestWaitSeconds = 1,
        LongestWaitSeconds = 3,
        WindUpSeconds = 0.4f,
        LungeTilesPerSecond = 25,
        StaggerSeconds = 0.6f,
    };

    private readonly TestSurroundings _surroundings = new();
    private readonly LevelOverseer _levelOverseer;
    private readonly StalkerMind _mind;

    public StalkerStrikeTests() : this(seed: 1)
    {
    }

    private StalkerStrikeTests(int seed)
    {
        _levelOverseer = new LevelOverseer(_surroundings);
        _mind = TestStalkerMind.In(_surroundings, _levelOverseer, Numbers, seed: seed);
    }

    [Fact]
    public void It_winds_up_for_a_moment_and_then_lunges_much_faster_than_a_Raider_walks()
    {
        var raider = RaiderAt(2);
        var windingUp = UntilItWindsUp(StalkerAt(0), raider);

        var ready = Until(() => _mind.Activity is StalkerActivity.Lunging, windingUp, out var seconds, raider);
        Assert.Equal(Numbers.WindUpSeconds, seconds, tolerance: 0.05f);
        Assert.Equal(windingUp.Centre, ready.Centre);

        var lunging = _mind.Decide(ready, [raider with { Centre = At(0, 5) }], Tick);
        Assert.True(lunging.Velocity.Length() > 2.5f * Tiles.ToPixels(Raider.TilesPerSecond));
    }

    [Fact]
    public void It_strikes_a_Raider_who_stays_where_they_are_once_and_stops_there()
    {
        var raider = RaiderAt(2);

        var struck = StruckWithinALunge(UntilItWindsUp(StalkerAt(0), raider), out var stalker, raider);

        Assert.Equal([raider], struck);
        Assert.InRange(stalker.Centre.DistanceTo(raider.Centre), Touching, Touching + 5);
    }

    /// <summary>From close by in Darkness, where it is hardest, with the time it takes to react to the growl.</summary>
    [Theory]
    [InlineData(90)]
    [InlineData(-90)]
    public void A_Raider_who_steps_aside_at_the_growl_is_missed(float degrees)
    {
        const float ReactionSeconds = 0.25f;
        var raider = RaiderAt(2);
        var stalker = UntilItWindsUp(StalkerAt(0), raider);
        var aside = stalker.Centre.DirectionTo(raider.Centre).Rotated(Mathf.DegToRad(degrees));
        List<ICharacter> struck = [];

        for (var seconds = 0f; seconds < 1; seconds += Tick)
        {
            var step = seconds < ReactionSeconds ? Vector2.Zero : aside * Tiles.ToPixels(Raider.TilesPerSecond) * Tick;
            raider = raider with { Centre = raider.Centre + step };
            stalker = Next(stalker, struck, raider);
        }

        Assert.Empty(struck);
    }

    [Fact]
    public void Only_the_first_Raider_in_its_way_is_struck()
    {
        var raider = _surroundings.AddLitRaider(10, reach: 4);
        var stalker = UntilItWindsUp(StalkerAt(0), raider);
        var between = new TestCharacter { Centre = stalker.Centre.Lerp(raider.Centre, 0.5f) };

        // In the order in which it would strike the wrong one if it took the first it is told of.
        var struck = StruckWithinALunge(stalker, out _, raider, between);

        Assert.Equal([between], struck);
    }

    [Fact]
    public void A_wall_stops_the_lunge_short_of_the_Raider()
    {
        var raider = _surroundings.AddLitRaider(10, reach: 4);
        var stalker = UntilItWindsUp(StalkerAt(0), raider);
        var toWall = Tiles.ToPixels(2);

        var after = stalker;
        while (after.Centre.DistanceTo(stalker.Centre) < toWall - 1)
        {
            after = _mind.Walk(after, Tick, [raider],
                (from, step) => stalker.Centre + (from + step - stalker.Centre).LimitLength(toWall))[^1];
            Assert.True(_mind.Activity is StalkerActivity.WindingUp or StalkerActivity.Lunging);
        }

        // The wall may have held up only a part of the last step, which it does not notice before the next one.
        _mind.Walk(after, 2 * Tick, [raider], (from, _) => from);
        Assert.NotEqual(StalkerActivity.Lunging, _mind.Activity);
        Assert.Null(_mind.Struck);
    }

    [Fact]
    public void It_does_not_Strike_while_a_wall_is_in_the_way()
    {
        var raider = _surroundings.AddLitRaider(5);
        _surroundings.AddLowBox(x: 3.5f, y: -1.5f, width: 0.5f, height: 3);
        _surroundings.AddLowBox(x: 6, y: -1.5f, width: 0.5f, height: 3);
        _surroundings.AddLowBox(x: 3.5f, y: -1.5f, width: 3, height: 0.5f);
        _surroundings.AddLowBox(x: 3.5f, y: 1, width: 3, height: 0.5f);

        Assert.DoesNotContain(Watch(StalkerAt(0), 8, raider), after => after.IsStriking);
    }

    /// <summary>As far from the middle as there is room for them, or a little, which is where one usually walks.</summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 0.5f)]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(1.5f, 10)]
    [InlineData(2, 18)]
    public void A_Raider_in_a_narrow_passage_is_struck_wherever_they_stand_in_it(float widthInTiles, float pixelsOffCentre)
    {
        _surroundings.AddBox(x: -30, y: -widthInTiles / 2 - 3, width: 60, height: 3);
        _surroundings.AddBox(x: -30, y: widthInTiles / 2, width: 60, height: 3);
        var raider = RaiderAt(2) with { Centre = At(2, 0) + new Vector2(0, pixelsOffCentre) };
        var roomToEitherSide = (Tiles.ToPixels(widthInTiles) - BodyWidth) / 2;

        var strikes = 0;
        var stalker = StalkerAt(0);
        for (var passed = 0f; passed < 15; passed += Tick)
        {
            stalker = _mind.Walk(stalker, Tick, [raider], (from, step) =>
                new Vector2(from.X + step.X, Mathf.Clamp(from.Y + step.Y, -roomToEitherSide, roomToEitherSide)))[^1];
            strikes += _mind.Struck is null ? 0 : 1;
        }

        Assert.InRange(strikes, 3, 10);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(90)]
    [InlineData(180)]
    public void A_Raider_who_keeps_walking_in_Darkness_is_struck_at_by_a_Stalker_right_behind_them(float turnedInDegrees)
    {
        var raider = RaiderAt(2);
        var stalker = StalkerAt(0);
        var walk = Vector2.Right.Rotated(Mathf.DegToRad(turnedInDegrees)) * Tiles.ToPixels(Raider.TilesPerSecond) * Tick;

        // At least the shortest wait, halved because of the Darkness.
        for (var seconds = 0f; _mind.Activity is not StalkerActivity.WindingUp; seconds += Tick)
        {
            Assert.True(seconds < 3.5f, "It never wound up");
            raider = raider with { Centre = raider.Centre + walk };
            stalker = Next(stalker, [], raider);
            Assert.True(_mind.Activity is not StalkerActivity.WindingUp || seconds > 0.45f, "It wound up without any wait");
        }
    }

    [Fact]
    public void A_Raider_who_walks_on_in_Darkness_through_a_Strike_can_get_away()
    {
        var raider = RaiderAt(2);
        var stalker = UntilItWindsUp(StalkerAt(0), raider);
        var walk = stalker.Centre.DirectionTo(raider.Centre).Orthogonal() * Tiles.ToPixels(Raider.TilesPerSecond) * Tick;

        for (var seconds = 0f; seconds < 1.5f; seconds += Tick)
        {
            raider = raider with { Centre = raider.Centre + walk };
            stalker = Next(stalker, [], raider);
        }

        Assert.Null(_mind.Noticed);
    }

    [Fact]
    public void A_Shot_during_the_wind_up_stops_the_Strike()
    {
        var raider = RaiderAt(2);
        var stalker = UntilItWindsUp(StalkerAt(0), raider);

        _mind.Stagger(stalker, raider);
        var after = Watch(stalker, Numbers.StaggerSeconds + 0.5f, raider);

        Assert.DoesNotContain(after, step => step.IsStriking);
    }

    [Fact]
    public void A_Shot_stops_a_lunge_too()
    {
        var raider = _surroundings.AddLitRaider(5);
        var lunging = UntilItLunges(raider);

        _mind.Stagger(lunging, raider);
        var intent = _mind.Decide(lunging, [raider], Tick);

        Assert.NotEqual(StalkerActivity.Lunging, _mind.Activity);
        Assert.Equal(Vector2.Zero, intent.Velocity);
    }

    [Fact]
    public void Steady_Light_stops_the_wind_up_without_a_lunge()
    {
        var raider = _surroundings.AddLitRaider(5);
        var stalker = Until(() => _mind.Activity is StalkerActivity.WindingUp, StalkerAt(0), out _, raider);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 6, HurtRadiusInTiles = 6, HurtPerSecondAtCentre = 1 });

        _mind.Decide(stalker, [raider], Tick);

        Assert.False(_mind.Activity is StalkerActivity.WindingUp or StalkerActivity.Lunging);
    }

    [Fact]
    public void Steady_Light_does_not_stop_a_lunge_under_way_but_makes_it_retreat_afterwards()
    {
        var raider = _surroundings.AddLitRaider(5);
        var lunging = UntilItLunges(raider);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 6, HurtRadiusInTiles = 6, HurtPerSecondAtCentre = 1 });

        var struck = StruckWithinALunge(lunging, out var stalker, raider);
        Assert.Equal([raider], struck);

        var retreat = _mind.Walk(stalker, 2, [raider]);
        Assert.Equal(StalkerActivity.Retreating, _mind.Activity);
        Assert.Equal(0, _levelOverseer.HurtTo(retreat[^1]));
    }

    [Fact]
    public void A_Raider_in_a_Hurt_Radius_is_struck_from_outside_of_it()
    {
        var raider = RaiderAt(15);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 9, HurtRadiusInTiles = 4, HurtPerSecondAtCentre = 1 });

        var watched = Watch(StalkerAt(0), 10, raider);

        Assert.Contains(watched, step => ReferenceEquals(step.Struck, raider));
        // It is still in there while it retreats afterwards.
        Assert.All(watched.TakeWhile(step => step.Struck is null).Where(step => step.Activity is not StalkerActivity.Lunging),
            step => Assert.Equal(0, _levelOverseer.HurtTo(step.Stalker)));
    }

    [Fact]
    public void A_Raider_too_deep_in_a_Hurt_Radius_is_only_circled()
    {
        var raider = RaiderAt(15);
        var light = new TestLight { Centre = raider.Centre, ReachInTiles = 10, HurtRadiusInTiles = 8, HurtPerSecondAtCentre = 1 };
        _surroundings.Add(light);

        var watched = Watch(StalkerAt(0), 15, raider);

        Assert.All(watched, step => Assert.False(step.IsStriking || _levelOverseer.IsExposed(step.Stalker.Centre)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Hit_or_miss_it_pulls_back_out_of_the_Light_and_circles_again(bool isHit)
    {
        var raider = RaiderAt(15);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 8 });
        var stalker = Until(() => _mind.Activity is StalkerActivity.Lunging, StalkerAt(0), out _, raider);
        // Still lit, so that it goes on after them.
        raider = isHit ? raider : raider with { Centre = raider.Centre + stalker.Centre.DirectionTo(raider.Centre).Orthogonal() * 80 };

        Assert.Equal(isHit, StruckWithinALunge(stalker, out stalker, raider).Count > 0);
        Assert.True(_levelOverseer.IsExposed(stalker.Centre));
        var after = Watch(stalker, 2.2f, raider);

        Assert.Contains(after, step => !_levelOverseer.IsExposed(step.Stalker.Centre));
        Assert.All(after.TakeWhile(step => _levelOverseer.IsExposed(step.Stalker.Centre)), step => Assert.True(step.Activity is StalkerActivity.Retreating));
        Assert.Contains(after, step => step.Activity is StalkerActivity.Circling);
    }

    [Fact]
    public void It_waits_a_varying_1_to_3_seconds_between_Strikes_at_a_Raider_who_watches_it_from_the_Light()
    {
        var waits = Waits(isLit: true, isWatching: true);

        Assert.All(waits, wait => Assert.InRange(wait, 0.95f, 3.1f));
        Assert.True(waits.Max() - waits.Min() > 1);
    }



    [Fact]
    public void It_waits_less_if_the_Raider_is_in_Darkness()
    {
        var usual = Waits(isLit: true, isWatching: true);
        var inDarkness = Waits(isLit: false, isWatching: true);

        Assert.True(inDarkness.Average() < 0.7f * usual.Average());
    }


    [Fact]
    public void It_waits_as_usual_if_the_Raider_in_Light_looks_away()
    {
        var usual = Waits(isLit: true, isWatching: true);
        var inLight = Waits(isLit: true, isWatching: false);

        Assert.Equal(inLight.Average(), usual.Average());
    }


    [Fact]
    public void Without_any_Darkness_it_strikes_again_and_again()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 100 });
        var raider = RaiderAt(8);

        var watched = Watch(StalkerAt(0), 12, raider);

        Assert.InRange(watched.Count(step => ReferenceEquals(step.Struck, raider)), 3, 10);
    }

    /// <summary>How long it circles before it winds up, for many Stalkers.</summary>
    private static List<float> Waits(bool isLit, bool isWatching) =>
        [.. Enumerable.Range(1, 30).Select(seed => new StalkerStrikeTests(seed).WaitFor(isLit, isWatching))];

    private float WaitFor(bool isLit, bool isWatching)
    {
        // Within reach of a lunge already, so that it need not come closer first.
        var raider = isLit ? _surroundings.AddLitRaider(2) : RaiderAt(2);
        var stalker = StalkerAt(0.2f);
        var seconds = 0f;
        for (; _mind.Activity is not StalkerActivity.WindingUp && seconds < 10; seconds += Tick)
        {
            var aim = raider.Centre.AngleToPoint(stalker.Centre) + (isWatching ? 0 : Mathf.Pi);
            stalker = Next(stalker, [], raider with { Aim = aim });
        }

        return seconds;
    }

    private TestCharacter UntilItWindsUp(TestCharacter stalker, ICharacter raider) =>
        Until(() => _mind.Activity is StalkerActivity.WindingUp, stalker, out _, raider);

    private TestCharacter UntilItLunges(ICharacter raider) => Until(() => _mind.Activity is StalkerActivity.Lunging, StalkerAt(0), out _, raider);

    private TestCharacter Until(Func<bool> isSo, TestCharacter stalker, out float seconds, params ICharacter[] raiders)
    {
        for (seconds = 0; !isSo(); seconds += Tick)
        {
            Assert.True(seconds < 15, "It never came to that");
            stalker = Next(stalker, [], raiders);
        }

        return stalker;
    }

    private List<ICharacter> StruckWithinALunge(TestCharacter stalker, out TestCharacter after, params ICharacter[] raiders)
    {
        List<ICharacter> struck = [];
        while (_mind.Activity is StalkerActivity.WindingUp or StalkerActivity.Lunging)
        {
            stalker = Next(stalker, struck, raiders);
        }

        after = stalker;
        return struck;
    }

    private TestCharacter Next(TestCharacter stalker, List<ICharacter> struck, params ICharacter[] raiders)
    {
        stalker = _mind.Walk(stalker, Tick, raiders)[^1];
        struck.AddRange(_mind.Struck is { } raider ? [raider] : []);
        return stalker;
    }

    private List<Step> Watch(TestCharacter stalker, float seconds, params ICharacter[] raiders)
    {
        List<Step> steps = [];
        for (var passed = 0f; passed < seconds; passed += Tick)
        {
            stalker = Next(stalker, [], raiders);
            steps.Add(new Step(stalker, _mind.Activity, _mind.Struck));
        }

        return steps;
    }

    private sealed record Step(
        TestCharacter Stalker, StalkerActivity Activity, ICharacter? Struck)
    {
        public bool IsStriking => Activity is StalkerActivity.WindingUp or StalkerActivity.Lunging;
    }

    private static TestCharacter StalkerAt(float x) => TestCharacter.Stalker() with { Centre = At(x, 0) };

    private static TestCharacter RaiderAt(float x) => new() { Centre = At(x, 0) };

    private static Vector2 At(float x, float y) => new(Tiles.ToPixels(x), Tiles.ToPixels(y));
}
