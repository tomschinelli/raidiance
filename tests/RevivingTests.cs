using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RevivingTests
{
    private readonly Reviving _reviving = new();
    private readonly TestDownedRaider _downed = new();

    [Fact]
    public void Holding_E_for_3_seconds_revives()
    {
        _reviving.Start(_downed);

        Hold(2.9f);
        Assert.True(_downed.CanBeRevived);
        Assert.Same(_downed, _reviving.Whom);

        Hold(0.2f);
        Assert.False(_downed.CanBeRevived);
        Assert.Null(_reviving.Whom);
        Assert.Equal(0, _reviving.Progress);
    }

    [Fact]
    public void The_progress_grows_evenly()
    {
        _reviving.Start(_downed);
        Assert.Equal(0, _reviving.Progress);

        Hold(1.5f);

        Assert.Equal(0.5f, _reviving.Progress, tolerance: 0.01f);
    }

    [Fact]
    public void Cancelling_loses_all_progress()
    {
        _reviving.Start(_downed);
        Hold(2.9f);

        _reviving.Cancel();

        Assert.False(_reviving.IsUnderway);
        Assert.Equal(0, _reviving.Progress);
        Hold(1);
        Assert.True(_downed.CanBeRevived);

        _reviving.Start(_downed);
        Hold(2.9f);
        Assert.True(_downed.CanBeRevived);
    }

    [Fact]
    public void It_ends_without_reviving_once_another_Raider_was_faster()
    {
        _reviving.Start(_downed);
        Hold(2.9f);
        _downed.StandUp();

        Hold(1);

        Assert.Equal(1, _downed.TimesStoodUp);
        Assert.False(_reviving.IsUnderway);
        Assert.Equal(0, _reviving.Progress);
    }

    private void Hold(float seconds)
    {
        const float Step = 1 / 60f;
        for (var passed = 0f; passed < seconds - Step / 2; passed += Step)
        {
            _reviving.ContinueIfStarted(Step);
        }
    }
}
