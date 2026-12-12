using System;
using System.Collections.Generic;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Which lens panels are missing this load (02-gameplay.md §5, user 2026-12-12: random 3 of N panels each load): a
    /// seeded random pick among the panels inside standing reach, spread around the lens so no two are neighbours.
    /// Plain C#, no Unity types.
    /// </summary>
    public static class LensPanelPicker
    {
        /// <summary>
        /// Indices into <paramref name="candidates"/> of <paramref name="count"/> panels: centre height within
        /// [<paramref name="minHeight"/>, <paramref name="maxHeight"/>] and at least <paramref name="minSpreadDegrees"/>
        /// apart in azimuth. The same seed gives the same picks. When too few panels fit the spread, the rest are the
        /// eligible ones farthest from the picks so far; when too few are eligible at all, fewer than
        /// <paramref name="count"/> are returned.
        /// </summary>
        public static int[] Pick(LensPanelCandidate[] candidates, int count, int seed, float minHeight, float maxHeight,
            float minSpreadDegrees)
        {
            var order = new List<int>();
            for (int i = 0; i < candidates.Length; i++)
            {
                float h = candidates[i].HeightAboveFloor;
                if (h >= minHeight && h <= maxHeight)
                {
                    order.Add(i);
                }
            }
            var rng = new Random(seed);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            var picked = new List<int>();
            for (int n = 0; n < order.Count && picked.Count < count; n++)
            {
                if (NearestSpread(candidates, picked, candidates[order[n]].AzimuthDegrees) >= minSpreadDegrees)
                {
                    picked.Add(order[n]);
                }
            }
            while (picked.Count < count && picked.Count < order.Count)
            {
                int best = -1;
                float bestSpread = -1f;
                for (int n = 0; n < order.Count; n++)
                {
                    if (picked.Contains(order[n]))
                    {
                        continue;
                    }
                    float spread = NearestSpread(candidates, picked, candidates[order[n]].AzimuthDegrees);
                    if (spread > bestSpread)
                    {
                        bestSpread = spread;
                        best = order[n];
                    }
                }
                picked.Add(best);
            }
            return picked.ToArray();
        }

        /// <summary>Smallest angular distance from <paramref name="azimuth"/> to the picked panels (180 when none).</summary>
        private static float NearestSpread(LensPanelCandidate[] candidates, List<int> picked, float azimuth)
        {
            float nearest = 180f;
            for (int i = 0; i < picked.Count; i++)
            {
                nearest = Math.Min(nearest, AngularDistance(azimuth, candidates[picked[i]].AzimuthDegrees));
            }
            return nearest;
        }

        /// <summary>Distance between two angles on the circle, 0..180°.</summary>
        public static float AngularDistance(float a, float b)
        {
            float d = Math.Abs((a - b) % 360f);
            return d > 180f ? 360f - d : d;
        }
    }
}
