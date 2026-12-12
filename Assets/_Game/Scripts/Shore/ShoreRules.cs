using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// When the player may step ashore or back into the boat (02-gameplay.md 4b). A step already offered stays
    /// offered until the value passes the limit plus a hysteresis margin, so the haptic tick does not repeat at the
    /// threshold.
    /// </summary>
    public static class ShoreRules
    {
        /// <summary>Bow → landing spot dock, m (same as the docking trigger).</summary>
        public const float AshoreReach = 1.5f;

        /// <summary>Boat speed limit for stepping ashore, m/s.</summary>
        public const float AshoreMaxSpeed = 0.8f;

        /// <summary>Body → nearer of the boat's bow and seat (horizontal), m.</summary>
        public const float StepInReach = 2.0f;

        /// <summary>Hysteresis on the distances, m.</summary>
        public const float DistanceHysteresis = 0.2f;

        /// <summary>Hysteresis on the boat speed, m/s.</summary>
        public const float SpeedHysteresis = 0.1f;

        /// <summary>True when stepping ashore is possible (<paramref name="offered"/> = it was possible last frame).</summary>
        public static bool CanStepAshore(float bowDistance, float boatSpeed, bool offered)
        {
            float reach = AshoreReach + (offered ? DistanceHysteresis : 0f);
            float speed = AshoreMaxSpeed + (offered ? SpeedHysteresis : 0f);
            // NaN compares false: a broken reading never offers a step.
            return bowDistance <= reach && boatSpeed <= speed;
        }

        /// <summary>True when stepping back into the boat is possible.</summary>
        public static bool CanStepIn(float seatDistance, bool offered)
        {
            return seatDistance <= StepInReach + (offered ? DistanceHysteresis : 0f);
        }

        /// <summary>
        /// True when walking is frozen in this chapter state (the <c>ChapterState</c> as an int): while the 360° memory
        /// plays the present-day room, floor included, is hidden, so the body must not move (it would fall through).
        /// </summary>
        public static bool FreezesWalking(int chapterState)
        {
            return chapterState == (int)MyVrGame.Core.Flow.ChapterState.Memory;
        }

        /// <summary>Distance on the ground plane (Y ignored).</summary>
        public static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// Horizontal distance from <paramref name="point"/> to the footprint of an oriented box (yaw of
        /// <paramref name="boxRotation"/> used, height ignored); 0 inside the footprint.
        /// </summary>
        public static float HorizontalDistanceToBox(Vector3 point, Vector3 boxCenter, Quaternion boxRotation, Vector3 halfExtents)
        {
            Vector3 local = Quaternion.Inverse(boxRotation) * (point - boxCenter);
            float dx = Mathf.Max(0f, Mathf.Abs(local.x) - halfExtents.x);
            float dz = Mathf.Max(0f, Mathf.Abs(local.z) - halfExtents.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
