using System;

namespace PilotCat.Core
{
    // How a Watch Dog flies
    public enum WeaveStyle { Straight, Bob, Zigzag }

    // The math for weaving Watch Dogs, as plain C# so tests can check it without a scene.
    public static class WeaveRules
    {
        // Chance that a new Watch Dog weaves. Goes from startChance at 0 Cat Nip up to
        // maxChance at fullAtCatNip, then times the difficulty (Easy < 1, Hard > 1).
        public static float WeaveChance(int catNip, float startChance, float maxChance, int fullAtCatNip, float difficulty)
        {
            float t = fullAtCatNip > 0 ? Clamp01((float)catNip / fullAtCatNip) : 1f;
            float chance = startChance + (maxChance - startChance) * t;
            return Clamp01(chance * Math.Max(0f, difficulty));
        }

        // Pick a style from two random numbers between 0 and 1.
        // weaveRoll decides IF it weaves, zigzagRoll decides bob or zigzag (zigzag only after zigzagFromCatNip).
        public static WeaveStyle PickStyle(float weaveRoll, float zigzagRoll, float weaveChance,
                                           int catNip, int zigzagFromCatNip, float zigzagShare)
        {
            if (weaveRoll >= weaveChance) return WeaveStyle.Straight;
            if (catNip >= zigzagFromCatNip && zigzagRoll < zigzagShare) return WeaveStyle.Zigzag;
            return WeaveStyle.Bob;
        }

        // How far up or down from its center line the dog is at this time.
        // size = how far it goes each way, wavesPerSecond = speed of the wave, phase (0 to 1) = where in the wave it starts.
        // Bob is a smooth wave; Zigzag is straight diagonal lines with sharp turns. Both start at 0 when phase is 0.
        public static float Offset(WeaveStyle style, float time, float size, float wavesPerSecond, float phase)
        {
            if (style == WeaveStyle.Straight || size <= 0f) return 0f;
            double x = time * wavesPerSecond + phase;

            if (style == WeaveStyle.Bob)
                return (float)(size * Math.Sin(x * 2.0 * Math.PI));

            // Zigzag: a triangle wave between -size and +size
            double u = x + 0.25;
            u -= Math.Floor(u);
            return (float)(size * (4.0 * Math.Abs(u - 0.5) - 1.0));
        }

        // Make the wave small enough to fit between minY and maxY
        public static float FitSize(float size, float minY, float maxY)
        {
            float room = Math.Max(0f, (maxY - minY) * 0.5f);
            return Math.Max(0f, Math.Min(size, room));
        }

        // Move the center line so the whole wave stays between minY and maxY
        public static float FitCenter(float y, float size, float minY, float maxY)
        {
            float low = minY + size, high = maxY - size;
            if (low > high) return (minY + maxY) * 0.5f;
            return Math.Max(low, Math.Min(high, y));
        }

        static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}