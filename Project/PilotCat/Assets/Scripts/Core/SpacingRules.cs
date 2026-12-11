using System;
using System.Collections.Generic;

namespace PilotCat.Core
{
    // Keeps Watch Dogs apart top-to-bottom so there's always a gap the plane can fly through.
    // Plain C# so tests can check it without a scene.
    // Each dog "takes" the space from its center line up and down by its reach
    // (half its height, plus however much of its weave counts).
    public static class SpacingRules
    {
        // Open space between two dogs, top to bottom. Negative = they overlap.
        public static float Gap(float centerA, float reachA, float centerB, float reachB)
        {
            return Math.Abs(centerA - centerB) - reachA - reachB;
        }

        // The smallest gap between a dog at this center and any of the nearby dogs
        public static float WorstGap(float center, float reach, IList<float> centers, IList<float> reaches)
        {
            float worst = float.MaxValue;
            int count = Math.Min(centers.Count, reaches.Count);
            for (int i = 0; i < count; i++)
                worst = Math.Min(worst, Gap(center, reach, centers[i], reaches[i]));
            return worst;
        }

        // Pick a center line between low and high that leaves at least minGap to every nearby dog.
        // Tries the preferred spot first, then each "try" (numbers from 0 to 1, random in the game),
        // then the very top and bottom. Takes the first spot that fits, so dogs stay spread out.
        // Returns false if nothing fits; best is then the roomiest spot it found.
        public static bool PickCenter(float preferred, float low, float high, float reach,
                                      IList<float> centers, IList<float> reaches, float minGap,
                                      IList<float> tries, out float best)
        {
            if (low > high)
            {
                float mid = (low + high) * 0.5f;
                low = mid; high = mid;
            }

            float first = Math.Max(low, Math.Min(high, preferred));
            best = first;
            if (centers == null || reaches == null || centers.Count == 0 || reaches.Count == 0) return true;

            float bestGap = WorstGap(first, reach, centers, reaches);
            if (bestGap >= minGap) return true;

            int tryCount = tries != null ? tries.Count : 0;
            for (int i = 0; i < tryCount + 2; i++)
            {
                float spot;
                if (i < tryCount)
                {
                    float t = Math.Max(0f, Math.Min(1f, tries[i]));
                    spot = low + (high - low) * t;
                }
                else
                {
                    spot = i == tryCount ? low : high;
                }

                float gap = WorstGap(spot, reach, centers, reaches);
                if (gap >= minGap) { best = spot; return true; }
                if (gap > bestGap) { bestGap = gap; best = spot; }
            }
            return false;
        }
    }
}