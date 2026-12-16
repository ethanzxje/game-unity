using System;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>Visual-only contact latch: clear the real water before firing another entry.
    /// Loaded curls are distance-spaced along a sweep relative to the hull, not repeated by a timer
    /// while a parked blade sits underwater. This is deliberately separate from controls/haptic logic.</summary>
    public struct Sea1BladeContact
    {
        [Flags]
        public enum Marks { None = 0, Entry = 1, Pull = 2, Lift = 4 }

        private bool latched;
        private float clearTime;
        private float wetTime;
        private float maxWet;
        private float sincePull;
        private float travel;

        public Marks Step(bool touching, float clearance, float submerged, float sweepSpeed, float relativeWaterSpeed,
            float force, float dt)
        {
            dt = Mathf.Max(0f, dt);
            if (!touching)
            {
                if (!latched)
                {
                    return Marks.None;
                }
                // Reject short misses as a moving wave slides along a feathered blade.
                clearTime = clearance >= .037f ? clearTime + dt : 0f;
                if (clearTime < .085f)
                {
                    return Marks.None;
                }
                bool wet = wetTime >= .06f && maxWet >= .13f;
                this = default;
                return wet ? Marks.Lift : Marks.None;
            }

            clearTime = 0f;
            wetTime += dt;
            maxWet = Mathf.Max(maxWet,submerged);
            if (!latched)
            {
                latched = true;
                sincePull = 0f;
                return Marks.Entry;
            }
            sincePull += dt;
            if (sweepSpeed < .20f || relativeWaterSpeed < .28f || submerged < .15f || force < 7f)
            {
                travel = Mathf.Max(0f,travel-.85f*dt);
                return Marks.None;
            }
            travel = Mathf.Min(.34f,travel+sweepSpeed*dt);
            if (travel >= .25f && sincePull >= .16f)
            {
                travel -= .25f;
                sincePull = 0f;
                return Marks.Pull;
            }
            return Marks.None;
        }
    }
}
