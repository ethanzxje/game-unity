using System;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Where the lens' hole faces at load (02-gameplay.md §5, user 2026-12-12: "the Fresnel ring to fit is at a random
    /// position"). Yaws are in degrees, 0 = the door (+Z), growing from +Z toward +X (<c>atan2(x, z)</c>), the same as
    /// the lens' beam. The hole turns with the lens, and the beam is the lens frame's forward, so the beam's yaw is the
    /// hole's yaw plus a fixed offset; the pick keeps that beam away from the sea so step 7 (turn the lens to the sea) is
    /// never already done at the start. Plain C#, no Unity types.
    /// </summary>
    public static class LensHoleYaw
    {
        /// <summary>The hole faces the door (the modeler's start, vendor README).</summary>
        public const float DoorYaw = 0f;

        /// <summary>Attempts at a random yaw before the fallback (the excluded arc is a small part of the circle).</summary>
        private const int MaxTries = 64;

        /// <summary>
        /// Hole yaw for this load, 0–360. Not <paramref name="random"/>: the door. Random: uniform over the circle for
        /// <paramref name="seed"/>, skipping every yaw whose beam (hole yaw + <paramref name="beamMinusHoleYaw"/>) is within
        /// <paramref name="minBeamAwayFromSea"/> of <paramref name="seaYaw"/>; the same seed gives the same yaw.
        /// </summary>
        public static float Pick(bool random, int seed, float beamMinusHoleYaw, float seaYaw, float minBeamAwayFromSea)
        {
            if (!random)
            {
                return DoorYaw;
            }
            var rng = new Random(seed);
            for (int i = 0; i < MaxTries; i++)
            {
                float hole = (float)(rng.NextDouble() * 360.0);
                if (BeamAwayFromSea(hole, beamMinusHoleYaw, seaYaw, minBeamAwayFromSea))
                {
                    return hole;
                }
            }
            // Only reachable with a huge exclusion: the beam pointing away from the sea.
            return Normalize(seaYaw + 180f - beamMinusHoleYaw);
        }

        /// <summary>True when the beam of a lens whose hole faces <paramref name="holeYaw"/> is at least <paramref name="minAway"/> from the sea.</summary>
        public static bool BeamAwayFromSea(float holeYaw, float beamMinusHoleYaw, float seaYaw, float minAway)
        {
            return AngularDistance(holeYaw + beamMinusHoleYaw, seaYaw) >= minAway;
        }

        /// <summary>Angle in [0, 360).</summary>
        public static float Normalize(float degrees)
        {
            float d = degrees % 360f;
            return d < 0f ? d + 360f : d;
        }

        /// <summary>Distance between two yaws on the circle, 0..180°.</summary>
        public static float AngularDistance(float a, float b)
        {
            float d = Math.Abs(Normalize(a) - Normalize(b));
            return d > 180f ? 360f - d : d;
        }
    }
}
