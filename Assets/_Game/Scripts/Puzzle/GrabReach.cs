using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Grab reach rules (02-gameplay.md controls table, user 2026-12-12): distances are measured from the palm point
    /// (the hand anchor moved by <c>PuzzleTuning.palmOffset</c> in the hand's frame), the grab radius is 15 cm.
    /// </summary>
    public static class GrabReach
    {
        /// <summary>Palm point of a hand at <paramref name="hand"/>, with the offset in the hand's own frame.</summary>
        public static Vector3 PalmPoint(Pose hand, Vector3 palmOffset) => hand.position + hand.rotation * palmOffset;

        /// <summary>
        /// Distance from <paramref name="local"/> (object frame) to a rim circle of <paramref name="radius"/> in the local
        /// XY plane around the origin (a round mirror's frame; its face looks along +Z), m.
        /// </summary>
        public static float RimDistance(Vector3 local, float radius)
        {
            float r = Mathf.Sqrt(local.x * local.x + local.y * local.y);
            float dr = r - radius;
            return Mathf.Sqrt(dr * dr + local.z * local.z);
        }

        /// <summary>Nearest point of that rim to <paramref name="local"/> (object frame); on the axis: the rim's +X point.</summary>
        public static Vector3 RimPoint(Vector3 local, float radius)
        {
            float r = Mathf.Sqrt(local.x * local.x + local.y * local.y);
            if (r < 1e-5f)
            {
                return new Vector3(radius, 0f, 0f);
            }
            return new Vector3(local.x / r * radius, local.y / r * radius, 0f);
        }

        /// <summary>True when the pressed button takes an object that grabs with <paramref name="objectButton"/>.</summary>
        public static bool Accepts(GrabButton objectButton, GrabButton pressed) =>
            objectButton == GrabButton.Either || objectButton == pressed;

        /// <summary>True while the hand still holds an object that grabs with <paramref name="objectButton"/>.</summary>
        public static bool StillHeld(GrabButton objectButton, bool gripDown, bool triggerDown)
        {
            switch (objectButton)
            {
                case GrabButton.Grip: return gripDown;
                case GrabButton.Trigger: return triggerDown;
                default: return gripDown || triggerDown;
            }
        }

        /// <summary>
        /// Pick order (user 2026-12-12: "the hand cannot take the mirror"): the distance is measured to the nearest point of
        /// the object (0 when the palm is inside it), so touching any part of it takes it; when two objects are equally
        /// near (the palm inside both) the one whose centre is nearer wins.
        /// </summary>
        public static bool Better(float distanceSq, float centreSq, float bestDistanceSq, float bestCentreSq)
        {
            const float Tie = 1e-6f;
            if (distanceSq < bestDistanceSq - Tie)
            {
                return true;
            }
            return distanceSq <= bestDistanceSq + Tie && centreSq < bestCentreSq;
        }

        /// <summary>True when <paramref name="grabPoint"/> is within <paramref name="radius"/> of the palm.</summary>
        public static bool InReach(Vector3 palm, Vector3 grabPoint, float radius) =>
            (grabPoint - palm).sqrMagnitude <= radius * radius;
    }
}
