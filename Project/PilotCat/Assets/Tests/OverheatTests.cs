using NUnit.Framework;
using PilotCat.Core;

public class OverheatTests
{
    static Overheat NewGun()
    {
        return new Overheat { ShotsToOverheat = 12, CoolDelay = 0.25f, CoolPerSecond = 0.9f, LockTime = 1.5f, UnlockBelow = 0.4f };
    }

    // Normal: 11 shots are fine, the 12th overheats and locks the gun
    [Test]
    public void TwelfthShot_Overheats()
    {
        var gun = NewGun();
        for (int i = 0; i < 11; i++) Assert.IsTrue(gun.TryFire());
        Assert.IsFalse(gun.Locked);

        bool overheated;
        Assert.IsTrue(gun.TryFire(out overheated), "the 12th shot still fires");
        Assert.IsTrue(overheated);
        Assert.IsTrue(gun.Locked);
        Assert.IsFalse(gun.TryFire(), "no shots while locked");
    }

    // Normal: cooling waits a moment after the last shot, then the bar goes down
    [Test]
    public void Cooling_StartsAfterTheDelay()
    {
        var gun = NewGun();
        gun.TryFire();
        float afterShot = gun.Heat;
        gun.Tick(0.2f);
        Assert.AreEqual(afterShot, gun.Heat, "still inside the delay");
        gun.Tick(0.1f);
        Assert.IsTrue(gun.Heat < afterShot, "cooling has started");
    }

    // Boundary: the lock lasts exactly LockTime, then the gun unlocks at the unlock level
    [Test]
    public void Lock_LastsExactlyTheLockTime()
    {
        var gun = NewGun();
        for (int i = 0; i < 12; i++) gun.TryFire();
        gun.Tick(1.49f);
        Assert.IsTrue(gun.Locked);
        gun.Tick(0.02f);
        Assert.IsFalse(gun.Locked);
        Assert.AreEqual(0.4f, gun.Heat, 0.0001f);
    }

    // Normal: Easy's faster cooling beats Hard's slower cooling
    [Test]
    public void DifficultyCooling_ChangesTheSpeed()
    {
        var easy = NewGun(); easy.CoolingMultiplier = 1.25f;
        var hard = NewGun(); hard.CoolingMultiplier = 0.8f;
        for (int i = 0; i < 6; i++) { easy.TryFire(); hard.TryFire(); }
        easy.Tick(0.25f); hard.Tick(0.25f);
        easy.Tick(0.3f); hard.Tick(0.3f);
        Assert.IsTrue(easy.Heat < hard.Heat);
    }

    // Failure: bad settings don't break the gun
    [Test]
    public void BadSettings_AreSafe()
    {
        var gun = new Overheat { ShotsToOverheat = 0, LockTime = -1f, CoolingMultiplier = -5f };
        bool overheated;
        gun.TryFire(out overheated);
        Assert.IsTrue(overheated, "0 shots counts as 1, so one shot overheats");
        gun.Tick(0.01f);
        Assert.IsFalse(gun.Locked, "a negative lock time unlocks right away");

        float before = gun.Heat;
        gun.Tick(1f);
        Assert.IsTrue(gun.Heat <= before, "a negative cooling multiplier never heats the gun up");

        gun.Tick(-3f);
        Assert.IsTrue(gun.Heat >= 0f && gun.Heat <= 1f);
    }
}