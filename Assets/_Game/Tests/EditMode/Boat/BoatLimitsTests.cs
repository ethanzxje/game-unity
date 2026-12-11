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

        [Test]
        public void RequiredDeceleration_MaxSpeed_NeedsMoreThanOneMetreFor3()
        {
            // v² / (2·d): 2.5 m/s within 1.0417 m is exactly 3 m/s².
            Assert.AreEqual(3f, BumperMath.RequiredDeceleration(2.5f, 1.0417f + 0.05f, 0.05f), 0.01f);
            Assert.AreEqual(0f, BumperMath.RequiredDeceleration(-1f, 0.5f, 0.05f), 0f, "moving away: nothing to do");
        }

        [Test]
        public void BrakeDeceleration_EngagesAtThresholdStaysOnWithHysteresisAndNeverExceedsMax()
        {
            Assert.AreEqual(0f, BumperMath.BrakeDeceleration(2.0f, 1f, 2.2f, 2.8f, false, 1f / 72f));
            Assert.AreEqual(2.3f, BumperMath.BrakeDeceleration(2.3f, 1f, 2.2f, 2.8f, false, 1f / 72f), 1e-5f);
            Assert.AreEqual(2.0f, BumperMath.BrakeDeceleration(2.0f, 1f, 2.2f, 2.8f, true, 1f / 72f), 1e-5f);
            Assert.AreEqual(2.8f, BumperMath.BrakeDeceleration(9f, 1f, 2.2f, 2.8f, true, 1f / 72f), 1e-5f,
                "07-comfort.md: collision deceleration ≤ 3 m/s²");
            Assert.AreEqual(0.72f, BumperMath.BrakeDeceleration(2.5f, 0.01f, 2.2f, 2.8f, true, 1f / 72f), 1e-4f,
                "never reverses the closing speed within one step");
        }
    }
}
