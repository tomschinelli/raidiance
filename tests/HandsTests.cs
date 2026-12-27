using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class HandsTests
{
    private static readonly Vector2 Raider = new(100, 100);

    private readonly Hands _hands = new();
    private readonly HandsHost _handsHost;
    private readonly TestUsable _switchable = new(Raider + new Vector2(10, 0), Usage.Switch);
    private readonly TestHoldable _portable;

    public HandsTests()
    {
        _handsHost = new HandsHost(_hands);
        _portable = new TestHoldable(Raider + new Vector2(20, 0), _hands);
    }

    [Fact]
    public void With_free_hands_E_acts_on_what_is_in_reach()
    {
        Assert.Same(_portable, _hands.WhatUseKeyActsOn(Raider, [_portable]));
        Assert.True(_handsHost.MayUse(Raider, _portable, Usage.Carry));
        Assert.Equal(Usage.Carry, _hands.Prompt(_portable));
    }

    [Fact]
    public void With_full_hands_E_acts_only_on_what_they_hold()
    {
        var another = new TestHoldable(Raider, _hands);
        _hands.Take(_portable);

        Assert.True(_hands.AreFull);
        Assert.Same(_portable, _hands.WhatUseKeyActsOn(Raider, [another, _switchable]));
        Assert.True(_handsHost.MayUse(Raider, _portable, Usage.PutDown));
        Assert.False(_handsHost.MayUse(Raider, _switchable, Usage.Switch));
        Assert.False(_handsHost.MayUse(Raider, another, Usage.Carry));
    }

    [Fact]
    public void Pressing_E_twice_before_the_host_answers_does_not_undo_the_first_press()
    {
        Assert.Equal(Usage.Carry, _hands.WhatUseKeyDoesTo(_portable));
        _hands.Take(_portable);
        Assert.False(_handsHost.MayUse(Raider, _portable, Usage.Carry));

        Assert.Equal(Usage.PutDown, _hands.WhatUseKeyDoesTo(_portable));
        _handsHost.LetGoIfHolding();
        Assert.False(_handsHost.MayUse(Raider, _portable, Usage.PutDown));
    }

    [Fact]
    public void The_prompt_to_put_it_down_shows_for_a_few_seconds()
    {
        _hands.Take(_portable);

        _hands.Tick(2);
        Assert.Equal(Usage.PutDown, _hands.Prompt(_portable));

        _hands.Tick(3);
        Assert.Null(_hands.Prompt(_portable));
        Assert.Equal(Usage.PutDown, _hands.WhatUseKeyDoesTo(_portable));
        Assert.Same(_portable, _hands.WhatUseKeyActsOn(Raider, []));
    }

    [Fact]
    public void The_prompt_shows_again_the_next_time_they_pick_it_up()
    {
        _hands.Take(_portable);
        _hands.Tick(5);
        _handsHost.LetGoIfHolding();

        _hands.Take(_portable);

        Assert.Equal(Usage.PutDown, _hands.Prompt(_portable));
    }

    [Fact]
    public void Letting_go_frees_the_hands()
    {
        _hands.Take(_portable);

        _handsHost.LetGoIfHolding();

        Assert.False(_hands.AreFull);
        Assert.Same(_switchable, _hands.WhatUseKeyActsOn(Raider, [_switchable]));
    }

    [Fact]
    public void Letting_go_with_free_hands_does_nothing()
    {
        _handsHost.LetGoIfHolding();

        Assert.False(_hands.AreFull);
    }

    private sealed class TestUsable(Vector2 centre, Usage? offers) : IUsable
    {
        public Vector2 Centre => centre;

        public Usage? Offers => offers;

        public void BeUsedByOnHost(Raider raider) => throw new NotSupportedException();
    }

    /// <summary>Has no other computers to tell, so the hands are empty at once.</summary>
    private sealed class TestHoldable(Vector2 centre, Hands hands) : IHoldable
    {
        public Vector2 Centre => centre;

        public Usage? Offers => Usage.Carry;

        public Usage OffersItsHolder => Usage.PutDown;

        public void BeUsedByOnHost(Raider raider) => throw new NotSupportedException();

        public void BeLetGoOnHost() => hands.Empty();
    }
}
