using NUnit.Framework;
using PilotCat.Core;

public class ScoreRulesTests
{
    // The plane can fly from x = -9 to x = 6, so the thirds split at -4 and 1
    const float Min = -9f, Max = 6f;

    // Normal: back, middle and front of the screen give x1, x2 and x3
    [Test]
    public void Zones_GiveOneTwoThree()
    {
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(-8f, Min, Max));
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(-1.5f, Min, Max));
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(5f, Min, Max));
    }

    // Boundary: just either side of each split, and the very edges
    [Test]
    public void ZoneEdges_LandInTheRightThird()
    {
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(-4.01f, Min, Max));
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(-3.99f, Min, Max));
        Assert.AreEqual(2, ScoreRules.ZoneMultiplier(0.99f, Min, Max));
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(1.01f, Min, Max));
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(Min, Min, Max));
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(Max, Min, Max));
    }

    // Failure: off the screen counts as the nearest end, and a broken range is always x1
    [Test]
    public void OutsideOrBrokenRange_IsSafe()
    {
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(-50f, Min, Max));
        Assert.AreEqual(3, ScoreRules.ZoneMultiplier(50f, Min, Max));
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(0f, 5f, 5f));
        Assert.AreEqual(1, ScoreRules.ZoneMultiplier(0f, 6f, -9f));
    }

    // Normal: each difficulty's multiplier applied to a 1500 score
    [Test]
    public void DifficultyMultipliers_ScaleTheScore()
    {
        Assert.AreEqual(1500, ScoreRules.ApplyMultiplier(1500, DifficultyRules.ScoreMultiplier(Difficulty.Easy)));
        Assert.AreEqual(2250, ScoreRules.ApplyMultiplier(1500, DifficultyRules.ScoreMultiplier(Difficulty.Normal)));
        Assert.AreEqual(3000, ScoreRules.ApplyMultiplier(1500, DifficultyRules.ScoreMultiplier(Difficulty.Hard)));
    }

    // Boundary: a half point rounds up, and 0 stays 0
    [Test]
    public void Rounding_HalfRoundsUp()
    {
        Assert.AreEqual(50, ScoreRules.ApplyMultiplier(33, 1.5f));
        Assert.AreEqual(0, ScoreRules.ApplyMultiplier(0, 2f));
    }

    // Failure: a zero or negative multiplier is ignored instead of wiping the score
    [Test]
    public void ZeroOrNegativeMultiplier_LeavesScoreAlone()
    {
        Assert.AreEqual(1500, ScoreRules.ApplyMultiplier(1500, 0f));
        Assert.AreEqual(1500, ScoreRules.ApplyMultiplier(1500, -1f));
    }

    // Normal: the Settings label shows a dot, never a comma
    [Test]
    public void MultiplierNumbers_ReadNicely()
    {
        Assert.AreEqual("1", DifficultyRules.MultiplierNumber(1f));
        Assert.AreEqual("1.5", DifficultyRules.MultiplierNumber(1.5f));
        Assert.AreEqual("2", DifficultyRules.MultiplierNumber(2f));
    }
}