using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    /// <summary>BoatLimits and BumperMath against 07-comfort.md "Limits" (2.5 m/s, 30 °/s, collision ≤ 3 m/s²).</summary>
    public sealed class BoatLimitsTests
    {
        [Test]
        public void Apply_InsideLimits_ChangesNothingAndCountsNothing()
        {
            var limits = new BoatLimits(2.5f, 30f);
            Vector3 v = new Vector3(1f, -0.3f, 2f);
            Vector3 w = new Vector3(0.4f, 0.5f, 0.1f);

            bool clamped = limits.Apply(ref v, ref w);

            Assert.IsFalse(clamped);
            Assert.AreEqual(new Vector3(1f, -0.3f, 2f), v);
            Assert.AreEqual(0, limits.ClampCount);
        }

        [Test]
        public void Apply_TooFast_ClampsHorizontalSpeedTo2Point5AndKeepsDirection()
        {
            var limits = new BoatLimits(2.5f, 30f);
            Vector3 v = new Vector3(3f, 0.2f, 4f);
            Vector3 w = Vector3.zero;

            bool clamped = limits.Apply(ref v, ref w);

            Assert.IsTrue(clamped);
            Assert.AreEqual(2.5f, new Vector2(v.x, v.z).magnitude, 1e-4f);
            Assert.AreEqual(0.75f, v.x / v.z, 1e-4f);
            Assert.AreEqual(0.2f, v.y, 1e-6f, "heave is not a comfort speed limit");
            Assert.AreEqual(1, limits.ClampCount);
        }

        [Test]
        public void Apply_YawTooFast_ClampsTo30DegreesPerSecond()
        {
            var limits = new BoatLimits(2.5f, 30f);
            Vector3 v = Vector3.zero;
            Vector3 w = new Vector3(0.1f, -1.2f, 0.2f);

            limits.Apply(ref v, ref w);

            Assert.AreEqual(-30f * Mathf.Deg2Rad, w.y, 1e-5f);
            Assert.AreEqual(0.1f, w.x, 1e-6f);
        }

        private const float Step72 = 1f / 72f;

        [Test]
        public void RequiredDeceleration_MaxSpeed_NeedsMoreThanOneMetreFor3()
        {
            // v² / (2·d): 2.5 m/s within 1.0417 m is exactly 3 m/s².
            Assert.AreEqual(3f, BumperMath.RequiredDeceleration(2.5f, 1.0417f + 0.05f, 0.05f, 0f), 0.01f);
            Assert.AreEqual(0f, BumperMath.RequiredDeceleration(-1f, 0.5f, 0.05f, 0f), 0f, "moving away: nothing to do");
        }

        [Test]
        public void RequiredDeceleration_SlowsToTheTouchSpeedAndBrakesHardInsideTheSkin()
        {
            // (v² − touch²) / (2·room): from 1 m/s to 0.5 m/s within 0.375 m is 1 m/s².
            Assert.AreEqual(1f, BumperMath.RequiredDeceleration(1f, 0.375f + 0.05f, 0.05f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, BumperMath.RequiredDeceleration(0.02f, 0.01f, 0.05f, 0.0278f), 0f,
                "at or under the touch speed the contact may finish the stop");
            Assert.AreEqual(float.MaxValue, BumperMath.RequiredDeceleration(0.055f, 0.03f, 0.05f, 0.0278f),
                "inside the skin and faster than the touch speed: no room left");
        }

        [Test]
        public void TouchSpeed_IsTheTouchDecelerationOverOneStep()
        {
            Assert.AreEqual(2f / 72f, BumperMath.TouchSpeed(2f, Step72), 1e-6f);
            Assert.AreEqual(0f, BumperMath.TouchSpeed(-1f, Step72), 0f);
        }

        [Test]
        public void BrakeDeceleration_EngagesAtThresholdStaysOnWithHysteresisAndNeverExceedsMax()
        {
            Assert.AreEqual(0f, BumperMath.BrakeDeceleration(2.0f, 1f, 2.2f, 2.8f, false, Step72, 0f));
            Assert.AreEqual(2.3f, BumperMath.BrakeDeceleration(2.3f, 1f, 2.2f, 2.8f, false, Step72, 0f), 1e-5f);
            Assert.AreEqual(2.0f, BumperMath.BrakeDeceleration(2.0f, 1f, 2.2f, 2.8f, true, Step72, 0f), 1e-5f);
            Assert.AreEqual(2.8f, BumperMath.BrakeDeceleration(9f, 1f, 2.2f, 2.8f, true, Step72, 0f), 1e-5f,
                "07-comfort.md: collision deceleration ≤ 3 m/s²");
            Assert.AreEqual(0.72f, BumperMath.BrakeDeceleration(2.5f, 0.01f, 2.2f, 2.8f, true, Step72, 0f), 1e-4f,
                "never reverses the closing speed within one step");
            Assert.AreEqual(0.72f, BumperMath.BrakeDeceleration(float.MaxValue, 0.03f, 2.2f, 2.8f, false, Step72, 0.02f), 1e-4f,
                "never brakes below the touch speed");
            Assert.AreEqual(0f, BumperMath.BrakeDeceleration(float.MaxValue, 0.02f, 2.2f, 2.8f, true, Step72, 0.02f), 0f);
        }

        /// <summary>
        /// Regression (RowBoatEdit1 swap): the bumper used to go idle under 0.08 m/s, the hull drifted through the
        /// skin and the contact stopped 0.055 m/s in one step = 3.55 m/s². Whatever the approach speed and the fixed
        /// step, the speed left for the contact is at most the touch deceleration over one step, under the 3 m/s² of
        /// 07-comfort.md, and the brake never exceeds its maximum.
        /// </summary>
        [Test]
        public void Approach_AnySpeedAndStep_ReachesTheWallUnderTheComfortLimit(
            [Values(0.03f, 0.05f, 0.055f, 0.07f, 0.08f, 0.1f, 0.3f, 1.04f, 2.5f)] float approach,
            [Values(72f, 90f, 120f)] float rate)
        {
            const float engage = 2.2f, max = 2.8f, skin = 0.05f, touchDeceleration = 2f;
            float dt = 1f / rate;
            float touch = BumperMath.TouchSpeed(touchDeceleration, dt);
            float v = approach, distance = 3f, peak = 0f;
            bool engaged = false;
            int steps = 0;
            while (distance > 0f && v > 1e-4f && steps++ < 20000)
            {
                float required = BumperMath.RequiredDeceleration(v, distance, skin, touch);
                float brake = BumperMath.BrakeDeceleration(required, v, engage, max, engaged, dt, touch);
                engaged = brake > 0f;
                peak = Mathf.Max(peak, brake);
                v -= brake * dt;
                distance -= v * dt;
            }
            Assert.LessOrEqual(distance, 0f, "slow approaches still touch");
            Assert.LessOrEqual(peak, max + 1e-4f);
            Assert.LessOrEqual(v / dt, touchDeceleration + 0.05f, "the contact stops this in one step, m/s²");
            Assert.Less(v / dt, 3f, "07-comfort.md: collision deceleration ≤ 3 m/s²");
        }
    }
}
