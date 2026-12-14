using NUnit.Framework;
using PilotCat.Core;

public class ZoneShiftTests
{
    // The plane flies from x = -11 to 11. Even thirds split at -3.67 and 3.67;
    // moved left by 1 they split at -4.67 and 2.67.
    const float Min = -11f, Max = 11f;

    // Normal: with a shift of 1, x = 3 is now in the x3 zone and x = -4.5 in x2
    [Test]
    public void ShiftOfOne_MakesTheFrontZoneBigger()
    {
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(3f, Min, Max), "x = 3 is x2 with even thirds");
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(3f, Min, Max, 1f));
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(-4.5f, Min, Max));
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(-4.5f, Min, Max, 1f));
    }

    // Boundary: just either side of the moved edges (-4.67 and 2.67)
    [Test]
    public void ShiftOfOne_EdgesLandInTheRightPlace()
    {
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(-4.7f, Min, Max, 1f));
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(-4.6f, Min, Max, 1f));
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(2.6f, Min, Max, 1f));
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(2.7f, Min, Max, 1f));
    }

    // Normal: a shift of 0 is exactly the old even thirds
    [Test]
    public void ShiftOfZero_IsTheSameAsBefore()
    {
        foreach (float x in new[] { -11f, -5f, -3.6f, 0f, 3.6f, 3.7f, 11f })
            Assert.AreEqual(ScoreRules.ZoneMultiplier(x, Min, Max), ScoreRules.ZoneMultiplier(x, Min, Max, 0f));
    }

    // Failure: huge shifts or a broken range don't break anything
    [Test]
    public void ExtremeShiftsAndBrokenRange_AreSafe()
    {
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(-11f, Min, Max, 100f), "everything is front");
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(11f, Min, Max, -100f), "everything is back");
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(0f, 5f, 5f, 1f), "broken range is always x1");
    }
}