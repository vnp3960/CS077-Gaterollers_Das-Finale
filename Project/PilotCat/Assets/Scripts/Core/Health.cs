namespace PilotCat.Core
{
    // Hit points for anything that can take damage: the player's hearts
    // in the boss fight and BossDogg's health bar.
    // Plain C# (not a MonoBehaviour), so tests can run it without a scene.
    public class Health
    {
        public int Max { get; }
        public int Current { get; private set; }

        public Health(int max)
        {
            Max = max < 1 ? 1 : max; // at least 1, so nothing starts dead
            Current = Max;
        }

        public bool IsDead => Current <= 0;

        // 1 = full, 0 = empty (drives the boss health bar)
        public float Fraction => (float)Current / Max;

        // Refused (returns false) if the amount isn't positive or it's already dead
        public bool TakeDamage(int amount = 1)
        {
            if (amount <= 0 || IsDead) return false;
            Current -= amount;
            if (Current < 0) Current = 0;
            return true;
        }

        public void Reset()
        {
            Current = Max;
        }
    }
}
