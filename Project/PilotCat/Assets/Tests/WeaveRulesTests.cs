using NUnit.Framework;
using PilotCat.Core;

public class WeaveRulesTests
{
    // Normal: about half weave at the start, about three quarters at 50 Cat Nip
    [Test]
    public void WeaveChance_RisesWithCatNip()
    {
        Assert.AreEqual(0.5f, WeaveRules.WeaveChance(0, 0.5f, 0.75f, 50, 1f), 0.0001f);
        Assert.AreEqual(0.625f, WeaveRules.WeaveChance(25, 0.5f, 0.75f, 50, 1f), 0.0001f);
        Assert.AreEqual(0.75f, WeaveRules.WeaveChance(50, 0.5f, 0.75f, 50, 1f), 0.0001f);
        Assert.AreEqual(0.75f, WeaveRules.WeaveChance(80, 0.5f, 0.75f, 50, 1f), 0.0001f, "stops rising after 50");
    }

    // Normal: Easy has fewer weavers, Hard has more, and it never goes past 100%
    [Test]
    public void WeaveChance_FollowsDifficulty()
    {
        float easy = WeaveRules.WeaveChance(0, 0.5f, 0.75f, 50, 0.6f);
        float hard = WeaveRules.WeaveChance(0, 0.5f, 0.75f, 50, 1.25f);
        Assert.IsTrue(easy < 0.5f && hard > 0.5f);
        Assert.AreEqual(1f, WeaveRules.WeaveChance(50, 0.5f, 0.75f, 50, 5f), 0.0001f);
    }

    // Boundary: zigzag only shows up once Cat Nip reaches the unlock number
    [Test]
    public void PickStyle_ZigzagUnlocksAt20CatNip()
    {
        Assert.AreEqual(WeaveStyle.Straight, WeaveRules.PickStyle(0.9f, 0f, 0.5f, 30, 20, 0.4f));
        Assert.AreEqual(WeaveStyle.Bob, WeaveRules.PickStyle(0.1f, 0f, 0.5f, 19, 20, 0.4f));
        Assert.AreEqual(WeaveStyle.Zigzag, WeaveRules.PickStyle(0.1f, 0f, 0.5f, 20, 20, 0.4f));
        Assert.AreEqual(WeaveStyle.Bob, WeaveRules.PickStyle(0.1f, 0.9f, 0.5f, 20, 20, 0.4f));
    }

    // Normal: both waves start on the center line and reach exactly the wave size, never past it
    [Test]
    public void Offset_StaysInsideTheWaveSize()
    {
        Assert.AreEqual(0f, WeaveRules.Offset(WeaveStyle.Bob, 0f, 2f, 0.5f, 0f), 0.0001f);
        Assert.AreEqual(0f, WeaveRules.Offset(WeaveStyle.Zigzag, 0f, 2f, 0.5f, 0f), 0.0001f);
        Assert.AreEqual(0f, WeaveRules.Offset(WeaveStyle.Straight, 3f, 2f, 0.5f, 0.3f), 0.0001f);

        float highest = 0f;
        for (int i = 0; i < 400; i++)
        {
            float t = i * 0.01f;
            float bob = WeaveRules.Offset(WeaveStyle.Bob, t, 2f, 0.5f, 0.1f);
            float zig = WeaveRules.Offset(WeaveStyle.Zigzag, t, 2f, 0.5f, 0.1f);
            Assert.IsTrue(bob >= -2.0001f && bob <= 2.0001f);
            Assert.IsTrue(zig >= -2.0001f && zig <= 2.0001f);
            if (zig > highest) highest = zig;
        }
        Assert.AreEqual(2f, highest, 0.02f, "zigzag reaches the top of its wave");
    }

    // Boundary: a wave near the edge gets moved in so the dog stays on screen
    [Test]
    public void Fit_KeepsTheWaveOnScreen()
    {
        Assert.AreEqual(2.5f, WeaveRules.FitCenter(4.4f, 2f, -4.5f, 4.5f), 0.0001f);
        Assert.AreEqual(-2.5f, WeaveRules.FitCenter(-5f, 2f, -4.5f, 4.5f), 0.0001f);
        Assert.AreEqual(1f, WeaveRules.FitCenter(1f, 2f, -4.5f, 4.5f), 0.0001f, "already fits");
        Assert.AreEqual(4.5f, WeaveRules.FitSize(9f, -4.5f, 4.5f), 0.0001f, "too big for the screen gets shrunk");
    }

    // Failure: bad settings don't break anything
    [Test]
    public void BadSettings_AreSafe()
    {
        Assert.AreEqual(1f, WeaveRules.WeaveChance(0, 0.5f, 1f, 0, 1f), 0.0001f, "0 Cat Nip target = full chance");
        Assert.AreEqual(0f, WeaveRules.WeaveChance(10, 0.5f, 0.75f, 50, -2f), 0.0001f, "negative difficulty = nobody weaves");
        Assert.AreEqual(0f, WeaveRules.Offset(WeaveStyle.Bob, 1f, -3f, 0.5f, 0f), 0.0001f, "negative size = no wave");
        Assert.AreEqual(0f, WeaveRules.FitSize(2f, 3f, -3f), 0.0001f, "min above max = no room");
        Assert.AreEqual(0f, WeaveRules.FitCenter(4f, 2f, 3f, -3f), 0.0001f, "min above max = middle");
    }
}