using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Easy rowing (02-gameplay.md "Rowing", RowingStyle.Easy), plain C#: the player only pushes and pulls the
    /// handles. The lift of each oar is chosen from the way its hand moves — pushing toward the bow drops the blade
    /// in, slowing down or coming back lifts it out — so the hands never have to rise and fall. Holding the grip or
    /// trigger is the mirror of that (reverse mode): pulling toward the stern or holding still keeps the blade in
    /// (back up, brake), moving toward the bow lifts it out (recover). The water still does all the pushing: only the
    /// lift angle is chosen for the player.
    /// </summary>
    public static class OarAssist
    {
        /// <summary>
        /// One step for one oar: <paramref name="handSweep"/> = sweep the hand points at (rad), <paramref name="hold"/>
        /// = the reverse hold (Trigger; the Grip holds the oar itself). Returns the lift to aim at (rad): blade in or blade out.
        /// <paramref name="pinHeight"/> = oarlock above the water, m.
        /// </summary>
        public static float Step(ref OarAssistState state, in OarGeometry g, float pinHeight, float handSweep, bool hold,
            float dt, in OarAssistParams p)
        {
            if (state.HasLast && dt > 0f && !float.IsNaN(handSweep))
            {
                float raw = (handSweep - state.LastSweep) / dt;
                float k = p.Smoothing > 0f ? 1f - Mathf.Exp(-dt / p.Smoothing) : 1f;
                state.Rate += (raw - state.Rate) * k;
            }
            if (!float.IsNaN(handSweep))
            {
                state.LastSweep = handSweep;
                state.HasLast = true;
            }
            if (hold != state.Reverse)
            {
                // Mode change: start clean, so the motion the hand is in the middle of catches no water by itself.
                state.Reverse = hold;
                state.BladeIn = false;
                state.Armed = false;
            }
            if (hold)
            {
                // Reverse: the mirror. Out while the hand goes toward the bow, in when it stops or pulls.
                if (state.Rate > p.DipRate)
                {
                    state.BladeIn = false;
                }
                else if (state.Rate < p.LiftRate)
                {
                    state.BladeIn = true;
                }
            }
            else
            {
                if (state.Rate < p.LiftRate)
                {
                    state.BladeIn = false;
                    state.Armed = true;
                }
                else if (state.Rate > p.DipRate && state.Armed)
                {
                    state.BladeIn = true;
                }
            }
            return state.BladeIn
                ? OarMath.LiftForBladeDepth(g, pinHeight, p.Depth)
                : OarMath.LiftForTipClearance(g, pinHeight, p.Clearance);
        }

        /// <summary>
        /// Share 0..1 of the blade force <paramref name="sinceEntry"/> s after the blade entered the water: rises
        /// evenly to 1 over <paramref name="rampSeconds"/> so a catch never jerks the boat (0 s = no ramp).
        /// </summary>
        public static float EntryRamp(float sinceEntry, float rampSeconds)
        {
            return rampSeconds > 0f ? Mathf.Clamp01(sinceEntry / rampSeconds) : 1f;
        }

        /// <summary>
        /// Share 0..1 of the blade force of a reverse pull at <paramref name="backwardSpeed"/> (m/s, positive =
        /// astern): 1 up to <paramref name="fade"/> under <paramref name="cap"/>, 0 at the cap — backing up never
        /// goes faster than the cap, without a hard stop.
        /// </summary>
        public static float ReverseLimit(float backwardSpeed, float cap, float fade)
        {
            return Mathf.Clamp01((cap - backwardSpeed) / Mathf.Max(1e-3f, fade));
        }

        /// <summary>
        /// Water grip of a push at <paramref name="forwardSpeed"/> (m/s ahead): the full <paramref name="grip"/> up to
        /// <paramref name="fade"/> under <paramref name="topSpeed"/>, none from the top speed on — near the comfort
        /// cap the blades feel the real water again, so the boat's top speed is set by the water, not by a clamp.
        /// </summary>
        public static float GripAtSpeed(float grip, float forwardSpeed, float topSpeed, float fade)
        {
            return grip * Mathf.Clamp01((topSpeed - forwardSpeed) / Mathf.Max(1e-3f, fade));
        }

        /// <summary>Forget the hand's motion (tracking lost, style changed): the blade is out until the next push.</summary>
        public static void Reset(ref OarAssistState state)
        {
            state = default;
        }

        /// <summary>
        /// Sweep for a hand at <paramref name="hand"/> (boat frame) in easy rowing: the handle goes as far toward the
        /// bow or the stern as the hand is, wherever the hand is sideways or in height — so the same push of the arm
        /// gives the same stroke for every arm length and grip width. Clamped to the oar's limits; a hand pose that
        /// is not a number keeps <paramref name="fallback"/>.
        /// </summary>
        public static float SweepForHand(in OarGeometry g, Vector3 hand, float fallback)
        {
            float z = hand.z - g.Pin.z;
            if (float.IsNaN(z) || float.IsInfinity(z))
            {
                return fallback;
            }
            float sweep = Mathf.Asin(Mathf.Clamp(z / Mathf.Max(0.05f, g.Inboard), -1f, 1f));
            return Mathf.Clamp(sweep, g.SweepMin, g.SweepMax);
        }

        /// <summary>
        /// 0..1: how much the course is held. 1 while both blades are in and both hands push at about the same rate
        /// (within the tolerance), fading to 0 as they differ more; the glide share while both blades are out (the
        /// boat keeps its heading between pushes); 0 when one oar rows alone or the hands move in opposite directions
        /// (pivot, brake) — steering is never resisted.
        /// </summary>
        public static float StraightFactor(in OarAssistState left, in OarAssistState right, in OarAssistParams p)
        {
            if (!left.BladeIn && !right.BladeIn)
            {
                return p.GlideShare;
            }
            if (!left.BladeIn || !right.BladeIn || left.Reverse != right.Reverse)
            {
                return 0f;
            }
            // Backing up: both pull. Rowing: both push.
            float l = left.Reverse ? -left.Rate : left.Rate;
            float r = right.Reverse ? -right.Rate : right.Rate;
            if (l <= 0f || r <= 0f)
            {
                return 0f;
            }
            float fast = Mathf.Max(l, r);
            float difference = 1f - Mathf.Min(l, r) / fast;
            // Full hold up to the tolerance, gone at twice the tolerance.
            return Mathf.Clamp01(2f - difference / Mathf.Max(1e-3f, p.StraightTolerance));
        }
    }
}
