using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RevivingTests
{
    private readonly Reviving _reviving = new();
    private readonly TestCharacter _downed = new() { IsDowned = true };

    [Fact]
    public void Holding_E_for_3_seconds_revives()
    {
        _reviving.Begin(_downed);

        Assert.False(Hold(2.9f));
        Assert.Same(_downed, _reviving.Whom);

        Assert.True(Hold(0.2f));
        Assert.Null(_reviving.Whom);
        Assert.Equal(0, _reviving.Progress);
    }

    [Fact]
    public void The_progress_grows_evenly()
    {
        _reviving.Begin(_downed);
        Assert.Equal(0, _reviving.Progress);

        Hold(1.5f);

        Assert.Equal(0.5f, _reviving.Progress, tolerance: 0.01f);
    }

    [Fact]
    public void Cancelling_loses_all_progress()
    {
        _reviving.Begin(_downed);
        Hold(2.9f);

        _reviving.Cancel();

        Assert.False(_reviving.IsUnderway);
        Assert.Equal(0, _reviving.Progress);
        Assert.False(Hold(1));

        _reviving.Begin(_downed);
        Assert.False(Hold(2.9f));
    }

    [Fact]
    public void It_ends_without_reviving_once_another_Raider_was_faster()
    {
        _reviving.Begin(_downed);
        Hold(2.9f);

        _downed.IsDowned = false;

        Assert.False(Hold(1));
        Assert.False(_reviving.IsUnderway);
        Assert.Equal(0, _reviving.Progress);
    }

    private bool Hold(float seconds)
    {
        const float Step = 1 / 60f;
        for (var passed = 0f; passed < seconds - Step / 2; passed += Step)
        {
            if (_reviving.Tick(Step))
            {
                return true;
            }
        }

        return false;
    }
}
