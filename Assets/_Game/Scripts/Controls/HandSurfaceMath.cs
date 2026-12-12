using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Math of the hand visual that stops at surfaces (02-gameplay.md controls "Hand visual vs. world", 07-comfort.md
    /// "Hands"): the palm sphere is swept from where the visual was toward the tracked palm, stops a skin short of
    /// what it hits and slides along it. No forces, no state; the ghost hand rule sits here too.
    /// </summary>
    public static class HandSurfaceMath
    {
        /// <summary>Sweeps per solve: the first move plus slides along one surface, a crease and a corner.</summary>
        public const int MaxSweeps = 4;

        /// <summary>Moves shorter than this are dropped (m).</summary>
        public const float MinMove = 1e-5f;

        private const float MinApproach = 1e-3f;

        /// <summary>
        /// How far the sphere centre may travel along <paramref name="direction"/> toward a hit at
        /// <paramref name="hitDistance"/> so that <paramref name="skin"/> m stay between sphere and surface (measured
        /// along the surface normal, so a grazing move does not creep into the skin). Never negative.
        /// </summary>
        public static float Advance(float hitDistance, Vector3 direction, Vector3 normal, float skin)
        {
            float approach = -Vector3.Dot(direction, normal);
            float back = approach > MinApproach ? skin / approach : skin;
            return Mathf.Max(0f, hitDistance - back);
        }

        /// <summary>The part of <paramref name="remaining"/> that does not go into the surface with unit <paramref name="normal"/>.</summary>
        public static Vector3 Slide(Vector3 remaining, Vector3 normal)
        {
            float into = Vector3.Dot(remaining, normal);
            return into < 0f ? remaining - normal * into : remaining;
        }

        /// <summary>The part of <paramref name="remaining"/> along the crease where two surfaces meet (zero when they are parallel).</summary>
        public static Vector3 SlideAlongCrease(Vector3 remaining, Vector3 firstNormal, Vector3 secondNormal)
        {
            Vector3 crease = Vector3.Cross(firstNormal, secondNormal);
            float sqr = crease.sqrMagnitude;
            if (sqr < 1e-8f)
            {
                return Vector3.zero;
            }
            return crease * (Vector3.Dot(remaining, crease) / sqr);
        }

        /// <summary>
        /// Where the palm sphere centre ends when it moves from <paramref name="from"/> (a free position) toward
        /// <paramref name="target"/>: at the target when nothing is in the way, otherwise on the surface (a
        /// <paramref name="skin"/> short of it), slid as far toward the target as the surfaces allow.
        /// </summary>
        public static Vector3 Solve(Vector3 from, Vector3 target, ISurfaceSweep sweep, float skin)
        {
            Vector3 position = from;
            Vector3 remaining = target - from;
            Vector3 previousNormal = Vector3.zero;
            bool hasPrevious = false;
            for (int i = 0; i < MaxSweeps; i++)
            {
                float distance = remaining.magnitude;
                if (distance < MinMove)
                {
                    break;
                }
                Vector3 direction = remaining / distance;
                // Look a skin further, so a surface just behind the target still keeps its skin.
                if (!sweep.Sweep(position, direction, distance + skin, out float hitDistance, out Vector3 normal))
                {
                    position += remaining;
                    break;
                }
                float travel = Advance(hitDistance, direction, normal, skin);
                if (travel >= distance)
                {
                    position += remaining;
                    break;
                }
                position += direction * travel;
                Vector3 left = direction * (distance - travel);
                Vector3 slid = Slide(left, normal);
                if (hasPrevious && Vector3.Dot(slid, previousNormal) < 0f)
                {
                    // Sliding on this surface would push into the one before: only the crease between them is free.
                    slid = SlideAlongCrease(left, previousNormal, normal);
                }
                previousNormal = normal;
                hasPrevious = true;
                remaining = slid;
            }
            return position;
        }

        /// <summary>Ghost hand rule (07-comfort.md, same limit as the oars): shown when the tracked hand is further than <paramref name="limit"/> from the visual.</summary>
        public static bool GhostVisible(bool tracked, float separation, float limit)
        {
            return tracked && separation > limit;
        }

        /// <summary>
        /// Ghost opacity: 0 at <paramref name="limit"/>, rising smoothly to <paramref name="maxAlpha"/> over
        /// <paramref name="fadeRange"/> m, so the ghost does not pop when the separation hovers at the limit.
        /// </summary>
        public static float GhostAlpha(float separation, float limit, float fadeRange, float maxAlpha)
        {
            if (separation <= limit)
            {
                return 0f;
            }
            float t = fadeRange > 0f ? Mathf.Clamp01((separation - limit) / fadeRange) : 1f;
            return maxAlpha * t * t * (3f - 2f * t);
        }

        /// <summary>
        /// True when the visual gives up its place and jumps to the tracked palm: always beyond
        /// <paramref name="resetSeparation"/> (rig moved: recenter, scene change), and beyond
        /// <paramref name="snapSeparation"/> when the tracked palm is in free space (the hand came out on the far side
        /// of something thin; skill vr-hands rule 5: no interpolation through walls).
        /// </summary>
        public static bool ShouldSnap(float separation, bool trackedIsFree, float snapSeparation, float resetSeparation)
        {
            return separation > resetSeparation || (trackedIsFree && separation > snapSeparation);
        }

        /// <summary>
        /// Cosine of the steepest angle from straight down at which the tracked palm counts as pushed down through a top
        /// surface (table, desk, tray): 0.7 ≈ within 45° of vertical.
        /// </summary>
        public const float PushedDownCos = 0.7f;

        /// <summary>
        /// True when the tracked palm lies (mostly) straight below the visual palm: the hand is pressed down into a
        /// table top. The snap through thin things is then refused even when the space under the top is free (user
        /// 2026-12-12: the hand dropped under the repair table, whose collider is only its 4 cm top); only the reset
        /// distance (rig moved) still jumps. Walls stay as they were: there the visual is beside the tracked palm.
        /// </summary>
        public static bool PushedDownThroughTop(Vector3 visualPalm, Vector3 trackedPalm)
        {
            Vector3 up = visualPalm - trackedPalm;
            float sqr = up.sqrMagnitude;
            return sqr > MinMove * MinMove && up.y >= PushedDownCos * Mathf.Sqrt(sqr);
        }
    }
}
