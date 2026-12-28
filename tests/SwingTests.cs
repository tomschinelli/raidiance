using Godot;
using Raidiance.Weapons;

namespace Raidiance.Tests;

public class SwingTests
{
    [Theory]
    [InlineData(SwingSide.Right, 50)]
    [InlineData(SwingSide.Left, -50)]
    public void The_blade_goes_from_its_side_past_the_aim_to_the_other_side(SwingSide side, float startsAtDegrees)
    {
        var swing = new Swing(side, seconds: 1, widthInDegrees: 100);
        Assert.Equal(startsAtDegrees, Mathf.RadToDeg(swing.BladeAngle), tolerance: 0.1f);

        swing.Continue(0.5f);
        Assert.Equal(0, Mathf.RadToDeg(swing.BladeAngle), tolerance: 0.1f);
        Assert.False(swing.IsOver);

        // A slow frame does not carry the blade too far.
        swing.Continue(0.7f);
        Assert.Equal(-startsAtDegrees, Mathf.RadToDeg(swing.BladeAngle), tolerance: 0.1f);
        Assert.True(swing.IsOver);
    }
}
