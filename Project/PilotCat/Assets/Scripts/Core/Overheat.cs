using System;

namespace PilotCat.Core
{
    // The gun's heat, as plain C# so tests can check it without a scene.
    // Heat goes from 0 (cool) to 1 (overheated). Every shot adds 1 / ShotsToOverheat.
    // When it hits 1 the gun locks for LockTime seconds while the bar drains to UnlockBelow,
    // then it unlocks and keeps cooling normally.
    public class Overheat
    {
        public int ShotsToOverheat = 12;
        public float CoolDelay = 0.25f;        // seconds after the last shot before it starts cooling
        public float CoolPerSecond = 0.9f;     // how much of the bar cools each second (1 = a full bar in 1 s)
        public float CoolingMultiplier = 1f;   // set by difficulty: 1.25 = cools 25% faster
        public float LockTime = 1.5f;          // seconds the gun is locked after overheating
        public float UnlockBelow = 0.4f;       // the bar level the gun unlocks at

        public float Heat { get; private set; }
        public bool Locked { get; private set; }

        float sinceShot = 999f;
        float lockTimer;

        // Try to shoot. Returns false (no shot) while locked.
        // overheatedNow is true on the shot that fills the bar.
        public bool TryFire(out bool overheatedNow)
        {
            overheatedNow = false;
            if (Locked) return false;

            Heat += 1f / Math.Max(1, ShotsToOverheat);
            sinceShot = 0f;

            if (Heat >= 0.999f)
            {
                Heat = 1f;
                Locked = true;
                lockTimer = Math.Max(0f, LockTime);
                overheatedNow = true;
            }
            return true;
        }

        public bool TryFire()
        {
            bool unused;
            return TryFire(out unused);
        }

        // Move time forward by dt seconds
        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            if (Locked)
            {
                lockTimer -= dt;
                float unlock = Clamp01(UnlockBelow);
                float t = LockTime > 0f ? Clamp01(1f - lockTimer / LockTime) : 1f;
                Heat = 1f + (unlock - 1f) * t;    // drains from full down to the unlock level
                if (lockTimer <= 0f)
                {
                    Locked = false;
                    Heat = unlock;
                    sinceShot = 0f;
                }
                return;
            }

            sinceShot += dt;
            if (sinceShot >= CoolDelay)
                Heat = Math.Max(0f, Heat - CoolPerSecond * Math.Max(0f, CoolingMultiplier) * dt);
        }

        static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}