namespace PilotCat.Core
{
    // Plain C# scoring rules for the anti-camping update, so tests can check them without a scene.
    public static class ScoreRules
    {
        // Kill multiplier from where the plane is: back third x1, middle third x2, front third x3.
        // Past either end counts as that end. A broken range (min not below max) is always x1.
        public static int ZoneMultiplier(float x, float minX, float maxX)
        {
            if (maxX <= minX) return 1;
            float t = (x - minX) / (maxX - minX);   // 0 = far back, 1 = far front
            if (t < 1f / 3f) return 1;
            if (t < 2f / 3f) return 2;
            return 3;
        }

        // Same, with both zone edges moved left by "shift" units, so the x3 zone is bigger and x1 smaller
        // (x2 keeps its width). 0 = even thirds; a negative shift moves the edges right.
        public static int ZoneMultiplier(float x, float minX, float maxX, float shift)
        {
            return ZoneMultiplier(x + shift, minX, maxX);
        }

        // A score after the difficulty multiplier, rounded to a whole number.
        // A multiplier of 0 or less would wipe the score, so it's ignored.
        public static int ApplyMultiplier(int score, float multiplier)
        {
            if (multiplier <= 0f) return score;
            return (int)System.Math.Round(score * (double)multiplier, System.MidpointRounding.AwayFromZero);
        }
    }
}