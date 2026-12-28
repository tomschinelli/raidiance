using Godot;
using Raidiance.Weapons;

namespace Raidiance.Tests;

public class SwingTests
{
    private const float Frame = 0.01f;

    // The Raider stands in the middle of the Level and aims to the right, so the right hand side is further down.
    private const float Aim = 0;

    private static readonly TestSwingNumbers Numbers = new()
    {
        SwingSeconds = 1,
        WidthInDegrees = 100,
        ReachInTiles = 2,
        StopSeconds = 0.5f,
        PullOutSeconds = 0.25f,
    };

    private readonly TestSurroundings _surroundings = new();

    [Theory]
    [InlineData(SwingSide.Right, 50)]
    [InlineData(SwingSide.Left, -50)]
    public void The_blade_goes_from_its_side_past_the_aim_to_the_other_side(SwingSide side, float startsAtDegrees)
    {
        var swing = SwingFrom(side);
        Assert.Equal(startsAtDegrees, Mathf.RadToDeg(swing.BladeDirection), tolerance: 0.1f);

        Continue(swing, 0.5f);
        Assert.Equal(0, Mathf.RadToDeg(swing.BladeDirection), tolerance: 0.1f);
        Assert.False(swing.IsOver);

        // A slow frame does not carry the blade too far.
        Continue(swing, 0.7f);
        Assert.Equal(-startsAtDegrees, Mathf.RadToDeg(swing.BladeDirection), tolerance: 0.1f);
        Assert.True(swing.IsOver);
    }

    [Theory]
    [InlineData(SwingSide.Right, 30)]
    [InlineData(SwingSide.Left, -30)]
    public void Of_two_Enemies_it_touches_the_one_on_the_side_it_comes_from(SwingSide side, float touchedAtDegrees)
    {
        var onTheRight = EnemyAt(degrees: 30);
        var onTheLeft = EnemyAt(degrees: -30);

        var touched = WhatTouches(SwingFrom(side), onTheLeft, onTheRight);

        Assert.Same(touchedAtDegrees > 0 ? onTheRight : onTheLeft, touched);
    }

    [Fact]
    public void In_one_slow_frame_it_still_touches_the_first_one()
    {
        var (first, second) = (EnemyAt(degrees: 30), EnemyAt(degrees: -30));

        var touched = SwingFrom(SwingSide.Right).ContinueUntilContact(5, Vector2.Zero, Aim, [second, first], _surroundings);

        Assert.Same(first, touched);
    }

    [Theory]
    [InlineData(2.4f, true)]
    [InlineData(2.6f, false)]
    public void It_reaches_to_the_edge_of_an_Enemy(float awayInTiles, bool isTouched)
    {
        var enemy = EnemyAt(degrees: 0, awayInTiles, radiusInTiles: 0.5f);

        var touched = WhatTouches(SwingFrom(SwingSide.Right), enemy);

        Assert.Equal(isTouched, touched is not null);
    }

    // From 1 tile away, a body with a radius of half a tile covers 30 degrees to each side.
    [Theory]
    [InlineData(78, true)]
    [InlineData(-78, true)]
    [InlineData(82, false)]
    [InlineData(-82, false)]
    [InlineData(180, false)]
    public void It_touches_nothing_beside_its_width(float degrees, bool isTouched)
    {
        var enemy = EnemyAt(degrees, awayInTiles: 1, radiusInTiles: 0.5f);

        var touched = WhatTouches(SwingFrom(SwingSide.Right), enemy);

        Assert.Equal(isTouched, touched is not null);
    }

    [Fact]
    public void A_player_who_turns_around_quickly_does_not_jump_over_an_Enemy()
    {
        var swing = SwingFrom(SwingSide.Right);
        var enemy = EnemyAt(degrees: 90);

        // The blade was on one side of the Enemy, and in the next frame it is on the other.
        var touched = swing.ContinueUntilContact(Frame, Vector2.Zero, aim: Mathf.DegToRad(80), [enemy], _surroundings);

        Assert.Same(enemy, touched);
    }

    [Fact]
    public void At_an_Enemy_the_blade_stops_for_a_moment_and_is_then_pulled_out()
    {
        var swing = SwingFrom(SwingSide.Right);
        Assert.NotNull(WhatTouches(swing, EnemyAt(degrees: 0)));

        Continue(swing, 0.45f);
        Assert.Equal(0, swing.PulledOut);

        Continue(swing, 0.2f);
        Assert.InRange(swing.PulledOut, 0.1f, 0.9f);
        Assert.False(swing.IsOver);

        Continue(swing, 0.2f);
        Assert.True(swing.IsOver);
    }

    [Fact]
    public void After_the_contact_the_blade_no_longer_follows_the_aim()
    {
        var swing = SwingFrom(SwingSide.Right);
        Assert.NotNull(WhatTouches(swing, EnemyAt(degrees: 0)));
        var atContact = swing.BladeDirection;

        Continue(swing, 0.2f, aim: 1);

        Assert.Equal(atContact, swing.BladeDirection);
    }

    [Fact]
    public void One_Swing_touches_only_one_Enemy()
    {
        IAttackable[] enemies = [EnemyAt(degrees: 5), EnemyAt(degrees: 0), EnemyAt(degrees: -40)];
        var swing = SwingFrom(SwingSide.Right);
        Assert.NotNull(WhatTouches(swing, enemies));

        Assert.Null(WhatTouches(swing, enemies));
    }

    [Fact]
    public void An_Enemy_behind_a_wall_is_not_touched()
    {
        _surroundings.AddBox(0.7f, -2, 0.2f, 4);

        var touched = WhatTouches(SwingFrom(SwingSide.Right), EnemyAt(degrees: 0));

        Assert.Null(touched);
    }

    [Fact]
    public void The_blade_goes_on_through_a_wall_and_stops_at_an_Enemy_that_is_not_behind_it()
    {
        // Small, so that it is only between the Raider and the Enemy that the blade comes to first.
        _surroundings.AddBox(0.7f, 0.2f, 0.2f, 0.4f);
        var (behindTheWall, beside) = (EnemyAt(degrees: 30), EnemyAt(degrees: -30));

        var touched = WhatTouches(SwingFrom(SwingSide.Right), behindTheWall, beside);

        Assert.Same(beside, touched);
    }

    [Fact]
    public void An_Enemy_in_front_of_a_wall_still_stops_the_blade()
    {
        _surroundings.AddBox(1.7f, -2, 0.2f, 4);

        var touched = WhatTouches(SwingFrom(SwingSide.Right), EnemyAt(degrees: 0, awayInTiles: 1.5f));

        Assert.NotNull(touched);
    }

    // The news of the contact can come before that of the aim, or before the blade is that far.
    [Theory]
    [InlineData(SwingSide.Right, 0)]
    [InlineData(SwingSide.Left, 0)]
    [InlineData(SwingSide.Right, 120)]
    [InlineData(SwingSide.Left, 120)]
    public void Told_of_a_contact_the_blade_points_into_that_Enemy(SwingSide side, float enemyAtDegrees)
    {
        var swing = SwingFrom(side);

        // It covers 30 degrees to each side of its middle.
        swing.StopAt(EnemyAt(enemyAtDegrees, awayInTiles: 1, radiusInTiles: 0.5f), Vector2.Zero);

        Assert.InRange(Mathf.RadToDeg(swing.BladeDirection), enemyAtDegrees - 25, enemyAtDegrees + 25);
        Assert.False(swing.IsOver);
    }

    private static Swing SwingFrom(SwingSide side) => new(side, Numbers, Aim);

    private static TestEnemy EnemyAt(float degrees, float awayInTiles = 1.5f, float radiusInTiles = 0.4f) => new()
    {
        ShownPosition = Vector2.FromAngle(Mathf.DegToRad(degrees)) * awayInTiles * Shared.Tiles.PixelsPerTile,
        BodyRadius = radiusInTiles * Shared.Tiles.PixelsPerTile,
    };

    private void Continue(Swing swing, float seconds, float aim = Aim) =>
        swing.ContinueUntilContact(seconds, Vector2.Zero, aim, [], _surroundings);

    private IAttackable? WhatTouches(Swing swing, params IAttackable[] enemies)
    {
        while (!swing.IsOver)
        {
            if (swing.ContinueUntilContact(Frame, Vector2.Zero, Aim, enemies, _surroundings) is { } enemy)
            {
                return enemy;
            }
        }

        return null;
    }
}

internal sealed record TestSwingNumbers : ISwingNumbers
{
    public float SwingSeconds { get; init; }
    public float WidthInDegrees { get; init; }
    public float ReachInTiles { get; init; }
    public float StopSeconds { get; init; }
    public float PullOutSeconds { get; init; }
}

internal sealed class TestEnemy : IAttackable
{
    public Vector2 ShownPosition { get; init; }
    public float BodyRadius { get; init; }
}
