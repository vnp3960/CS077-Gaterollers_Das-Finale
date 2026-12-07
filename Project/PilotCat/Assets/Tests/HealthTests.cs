using NUnit.Framework;
using PilotCat.Core;

public class HealthTests
{
    // Normal: one hit from 3 hearts leaves 2
    [Test]
    public void OneHit_FromThreeHearts_LeavesTwo()
    {
        var hearts = new Health(3);
        Assert.IsTrue(hearts.TakeDamage());
        Assert.AreEqual(2, hearts.Current);
        Assert.IsFalse(hearts.IsDead);
    }

    // Boundary: the 3rd hit is fatal, a 4th is refused and it stays at 0
    [Test]
    public void ThirdHit_IsFatal_FourthRefused()
    {
        var hearts = new Health(3);
        hearts.TakeDamage();
        hearts.TakeDamage();
        Assert.IsFalse(hearts.IsDead, "2 hits should leave 1 heart");
        Assert.IsTrue(hearts.TakeDamage());
        Assert.IsTrue(hearts.IsDead);
        Assert.IsFalse(hearts.TakeDamage(), "no damage after death");
        Assert.AreEqual(0, hearts.Current);
    }

    // Failure: zero or negative damage does nothing
    [Test]
    public void ZeroOrNegativeDamage_IsRefused()
    {
        var hearts = new Health(3);
        Assert.IsFalse(hearts.TakeDamage(0));
        Assert.IsFalse(hearts.TakeDamage(-2));
        Assert.AreEqual(3, hearts.Current);
    }

    // Normal: the boss bar is half full at 15 of 30
    [Test]
    public void BossBar_IsHalf_At15Of30()
    {
        var boss = new Health(30);
        boss.TakeDamage(15);
        Assert.AreEqual(0.5f, boss.Fraction);
    }

    // Boundary: a big hit can't push health below 0
    [Test]
    public void OverkillDamage_StopsAtZero()
    {
        var boss = new Health(5);
        Assert.IsTrue(boss.TakeDamage(99));
        Assert.AreEqual(0, boss.Current);
        Assert.AreEqual(0f, boss.Fraction);
    }

    // Failure: a max below 1 is raised to 1, so nothing starts dead
    [Test]
    public void MaxBelowOne_IsRaisedToOne()
    {
        var h = new Health(0);
        Assert.AreEqual(1, h.Max);
        Assert.IsFalse(h.IsDead);
    }
}