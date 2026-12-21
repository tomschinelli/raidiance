using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RedEdgeTests
{
    private readonly RedEdge _edge = new();

    [Fact]
    public void Nothing_is_red_at_full_health_or_above_the_last_third()
    {
        foreach (var side in RedEdge.Sides)
        {
            Assert.Equal(0, _edge.Strength(side, healthFraction: 1));
            Assert.Equal(0, _edge.Strength(side, healthFraction: 0.67f));
        }
    }

    [Fact]
    public void A_Strike_flashes_strongest_on_the_side_it_came_from_and_weakest_on_the_opposite()
    {
        _edge.Flash(towards: Vector2.Right);

        var strengths = RedEdge.Sides.ToDictionary(side => side, side => _edge.Strength(side, 1));

        Assert.Equal(strengths.Values.Max(), strengths[Vector2.Right]);
        Assert.Equal(strengths.Values.Min(), strengths[Vector2.Left]);
        Assert.True(strengths[Vector2.Right] > strengths[Vector2.Up]);
        Assert.True(strengths[Vector2.Left] > 0, "also the far side flashes a little");
    }

    [Fact]
    public void The_flash_fades_away()
    {
        _edge.Flash(Vector2.Up);
        var before = _edge.Strength(Vector2.Up, 1);

        _edge.Tick(RedEdge.FlashSeconds / 2);
        var halfway = _edge.Strength(Vector2.Up, 1);
        _edge.Tick(RedEdge.FlashSeconds);

        Assert.InRange(halfway, 0.01f, before - 0.01f);
        Assert.Equal(0, _edge.Strength(Vector2.Up, 1));
    }

    [Fact]
    public void In_the_last_third_the_edge_stays_faintly_red_all_round_and_less_than_a_flash()
    {
        _edge.Flash(Vector2.Down);
        var flash = _edge.Strength(Vector2.Down, 1 / 3f);
        _edge.Tick(RedEdge.FlashSeconds);

        foreach (var side in RedEdge.Sides)
        {
            Assert.InRange(_edge.Strength(side, 1 / 3f), 0.01f, flash - 0.01f);
        }
    }

    [Fact]
    public void A_strength_is_never_negative_or_above_one()
    {
        _edge.Flash(Vector2.Left);
        _edge.Flash(Vector2.Left);

        foreach (var side in RedEdge.Sides)
        {
            Assert.InRange(_edge.Strength(side, 0), 0, 1);
        }
    }
}
