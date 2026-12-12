namespace PilotCat.Core
{
    // The three difficulty levels. The number is what gets saved, so don't reorder them.
    public enum Difficulty { Easy = 0, Normal = 1, Hard = 2 }

    // Plain C# rules for difficulty (not a MonoBehaviour), so tests can check them without a scene.
    public static class DifficultyRules
    {
        public const Difficulty Default = Difficulty.Normal;

        // Turns a saved number back into a difficulty.
        // Anything unknown (a damaged or hand-edited save) safely becomes Normal.
        public static Difficulty FromSaved(int saved)
        {
            switch (saved)
            {
                case 0: return Difficulty.Easy;
                case 1: return Difficulty.Normal;
                case 2: return Difficulty.Hard;
                default: return Default;
            }
        }

        // "EASY", "NORMAL" or "HARD" for buttons and labels
        public static string Label(Difficulty difficulty)
        {
            return difficulty.ToString().ToUpper();
        }

        // A spawn or shooting timer after difficulty: a rate of 2 means twice as often, so half the wait.
        // A rate of 0 or less would break the timer, so it's ignored (no change).
        public static float ScaleInterval(float interval, float rate)
        {
            if (rate <= 0f) return interval;
            return interval / rate;
        }

        // Boss health after difficulty, rounded, and never below 1
        public static int ScaleHealth(int health, float multiplier)
        {
            int scaled = (int)System.Math.Round(health * (double)multiplier);
            return scaled < 1 ? 1 : scaled;
        }

        // Final score multiplier for each difficulty. Change the numbers here.
        public static float ScoreMultiplier(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 1f;
                case Difficulty.Hard: return 2f;
                default: return 1.5f;
            }
        }

        // "1", "1.5", "2" (always with a dot, whatever the computer's language)
        public static string MultiplierNumber(float multiplier)
        {
            return multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}