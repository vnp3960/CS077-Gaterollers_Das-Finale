using NUnit.Framework;
using PilotCat.Core;

public class DifficultyTests
{
    // Normal: each saved number loads the right difficulty
    [Test]
    public void SavedNumbers_LoadTheRightDifficulty()
    {
        Assert.AreEqual(Difficulty.Easy, DifficultyRules.FromSaved(0));
        Assert.AreEqual(Difficulty.Normal, DifficultyRules.FromSaved(1));
        Assert.AreEqual(Difficulty.Hard, DifficultyRules.FromSaved(2));
    }

    // Boundary: one step past either end falls back to Normal
    [Test]
    public void JustOutsideTheRange_FallsBackToNormal()
    {
        Assert.AreEqual(Difficulty.Normal, DifficultyRules.FromSaved(-1));
        Assert.AreEqual(Difficulty.Normal, DifficultyRules.FromSaved(3));
    }

    // Failure: a damaged saved value doesn't crash, it just becomes Normal
    [Test]
    public void DamagedSaveValue_FallsBackToNormal()
    {
        Assert.AreEqual(Difficulty.Normal, DifficultyRules.FromSaved(999));
        Assert.AreEqual(Difficulty.Normal, DifficultyRules.FromSaved(int.MinValue));
    }

    // Normal: a higher spawn rate means a shorter wait between Watch Dogs
    [Test]
    public void HigherSpawnRate_ShortensTheWait()
    {
        Assert.AreEqual(0.5f, DifficultyRules.ScaleInterval(1f, 2f));
        Assert.IsTrue(DifficultyRules.ScaleInterval(1f, 1.4f) < 1f, "Hard should spawn more often");
        Assert.IsTrue(DifficultyRules.ScaleInterval(1f, 0.7f) > 1f, "Easy should spawn less often");
    }

    // Boundary: Hard turns 25 boss health into 35, and health never drops below 1
    [Test]
    public void BossHealth_ScalesAndNeverDropsBelowOne()
    {
        Assert.AreEqual(35, DifficultyRules.ScaleHealth(25, 1.4f));
        Assert.AreEqual(1, DifficultyRules.ScaleHealth(25, 0.01f));
    }

    // Failure: a zero or negative rate is ignored instead of breaking the spawn timer
    [Test]
    public void ZeroOrNegativeRate_LeavesTheTimerAlone()
    {
        Assert.AreEqual(1.5f, DifficultyRules.ScaleInterval(1.5f, 0f));
        Assert.AreEqual(1.5f, DifficultyRules.ScaleInterval(1.5f, -2f));
        Assert.AreEqual(1, DifficultyRules.ScaleHealth(25, -1f));
    }
}