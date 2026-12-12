using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Shore.Tests
{
    /// <summary>
    /// 02-gameplay.md 4b "On foot" and 07-comfort.md (walking comfort, 2026-12-12): one walk speed 1.4 m/s reached in
    /// ≈ 0.05 s (30 m/s²), stick start 0.35 / stop 0.2 (hysteresis), back/side 60 %, vertical speed on slopes ≤ 0.5 m/s,
    /// head-relative heading.
    /// </summary>
    public sealed class WalkMathTests
    {
        private const float Tol = 1e-4f;
        private const float Dt = 1f / 72f;
        private static readonly WalkParams P = WalkParams.Default;

        [Test]
        public void Default_MatchesDesignNumbers()
        {
            Assert.AreEqual(1.4f, P.MaxSpeed, Tol);
            Assert.AreEqual(30f, P.Acceleration, Tol);
            Assert.AreEqual(0.35f, P.StartThreshold, Tol);
            Assert.AreEqual(0.2f, P.StopThreshold, Tol);
            Assert.AreEqual(0.6f, P.SideBackFactor, Tol);
            Assert.AreEqual(0.5f, P.MaxVerticalSpeed, Tol);
            Assert.AreEqual(0.84f, P.MinWalkSpeed, Tol);
        }

        [Test]
        public void IsWalking_StartsOnlyPastStartThreshold()
        {
            Assert.IsFalse(WalkMath.IsWalking(new Vector2(0f, 0.3f), false, P));
            Assert.IsTrue(WalkMath.IsWalking(new Vector2(0f, 0.4f), false, P));
        }

        [Test]
        public void IsWalking_KeepsWalkingBetweenThresholds_Hysteresis()
        {
            // A thumb resting at 0.3 does not toggle: walking stays on, rest stays rest.
            Assert.IsTrue(WalkMath.IsWalking(new Vector2(0.3f, 0f), true, P));
            Assert.IsFalse(WalkMath.IsWalking(new Vector2(0.3f, 0f), false, P));
        }

        [Test]
        public void IsWalking_StopsUnderStopThreshold()
        {
            Assert.IsFalse(WalkMath.IsWalking(new Vector2(0.1f, 0.1f), true, P));
        }

        [Test]
        public void IsWalking_NaN_Released()
        {
            Assert.IsFalse(WalkMath.IsWalking(new Vector2(float.NaN, 1f), true, P));
        }

        [Test]
        public void WalkStickDirection_PastStart_IsStickDirection()
        {
            Vector2 d = WalkMath.WalkStickDirection(new Vector2(0.6f, 0f), new Vector2(0f, 1f), P);
            Assert.AreEqual(1f, d.x, Tol);
            Assert.AreEqual(0f, d.y, Tol);
        }

        [Test]
        public void WalkStickDirection_NearCentreWhileWalking_KeepsLastDirection()
        {
            // Releasing the thumb: at 0.25 the stick points anywhere; the walk keeps its heading until it stops.
            Vector2 d = WalkMath.WalkStickDirection(new Vector2(-0.2f, -0.15f), new Vector2(0f, 1f), P);
            Assert.AreEqual(0f, d.x, Tol);
            Assert.AreEqual(1f, d.y, Tol);
        }

        [Test]
        public void WalkStickDirection_NaN_KeepsLastDirection()
        {
            Vector2 d = WalkMath.WalkStickDirection(new Vector2(float.NaN, 1f), new Vector2(1f, 0f), P);
            Assert.AreEqual(1f, d.x, Tol);
        }

        [Test]
        public void DesiredVelocity_NotWalking_Zero()
        {
            Assert.AreEqual(Vector3.zero, WalkMath.DesiredVelocity(new Vector2(0f, 1f), 0f, false, P));
        }

        [Test]
        public void DesiredVelocity_PartialStick_FullWalkSpeed_Quantized()
        {
            // Speed does not follow the stick's travel: half a push walks at the same 1.4 m/s.
            Assert.AreEqual(1.4f, WalkMath.DesiredVelocity(new Vector2(0f, 0.4f), 0f, true, P).magnitude, Tol);
            Assert.AreEqual(1.4f, WalkMath.DesiredVelocity(new Vector2(0f, 1f), 0f, true, P).magnitude, Tol);
        }

        [Test]
        public void DesiredVelocity_FullForwardYaw0_IsPlusZ()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(0f, 1f), 0f, true, P);
            Assert.AreEqual(0f, v.x, Tol);
            Assert.AreEqual(0f, v.y, Tol);
            Assert.AreEqual(1.4f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_Yaw90_ForwardIsPlusX()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(0f, 1f), 90f, true, P);
            Assert.AreEqual(1.4f, v.x, Tol);
            Assert.AreEqual(0f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_SideStep_IsPlusXAt60Percent()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(1f, 0f), 0f, true, P);
            Assert.AreEqual(0.84f, v.x, Tol);
            Assert.AreEqual(0f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_Back_IsMinusZAt60Percent()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(0f, -1f), 0f, true, P);
            Assert.AreEqual(-0.84f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_AnyDirection_Between60And100Percent()
        {
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                Vector2 stick = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.5f;
                float speed = WalkMath.DesiredVelocity(stick, i * 7f, true, P).magnitude;
                Assert.LessOrEqual(speed, 1.4f + Tol);
                Assert.GreaterOrEqual(speed, 0.84f - Tol);
            }
        }

        [Test]
        public void StepVelocity_FromRest_ReachesWalkSpeedWithin006Seconds()
        {
            Vector3 desired = new Vector3(0f, 0f, 1.4f);
            Vector3 v = Vector3.zero;
            int frames = 0;
            while (v.magnitude < 1.4f - Tol && frames < 1000)
            {
                Vector3 next = WalkMath.StepVelocity(v, desired, P.Acceleration, Dt);
                Assert.LessOrEqual((next - v).magnitude / Dt, 30f + 1e-2f, "acceleration cap");
                v = next;
                frames++;
            }
            Assert.LessOrEqual(frames * Dt, 0.06f, "brief acceleration (Meta: instant velocity changes)");
        }

        [Test]
        public void StepVelocity_StickReleased_StopsWithin006Seconds()
        {
            Vector3 v = new Vector3(1.4f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                v = WalkMath.StepVelocity(v, Vector3.zero, P.Acceleration, Dt);
            }
            Assert.AreEqual(0f, v.magnitude, Tol);
        }

        [Test]
        public void StepVelocity_ZeroDt_Unchanged()
        {
            Vector3 v = new Vector3(0.5f, 0f, 0.2f);
            Assert.AreEqual(v, WalkMath.StepVelocity(v, Vector3.zero, P.Acceleration, 0f));
        }

        [Test]
        public void StepVelocity_IgnoresVertical()
        {
            Vector3 v = WalkMath.StepVelocity(Vector3.zero, new Vector3(0f, 5f, 0f), P.Acceleration, 1f);
            Assert.AreEqual(0f, v.y, Tol);
        }

        [Test]
        public void SlopeSpeedCap_Flat_NoCap()
        {
            Assert.IsTrue(float.IsPositiveInfinity(WalkMath.SlopeSpeedCap(Vector3.up, Vector3.forward, 0.5f)));
        }

        [Test]
        public void SlopeSpeedCap_31DegreeRampUpOrDown_VerticalAtMostHalfMeterPerSecond()
        {
            // The WoodHouse stair ramp: 1.14 m up over 1.86 m (≈ 31.5°), walking up it along −Z.
            Vector3 along = new Vector3(0f, 1.14f, -1.86f).normalized;
            Vector3 normal = Vector3.Cross(along, Vector3.right).normalized;
            if (normal.y < 0f)
            {
                normal = -normal;
            }
            float tan = 1.14f / 1.86f;
            float up = WalkMath.SlopeSpeedCap(normal, Vector3.back, 0.5f);
            float down = WalkMath.SlopeSpeedCap(normal, Vector3.forward, 0.5f);
            Assert.AreEqual(0.5f, up * tan, 1e-3f, "vertical speed at the cap = 0.5 m/s");
            Assert.AreEqual(up, down, 1e-4f, "same cap downhill");
            Assert.Less(up, 1.4f, "the ramp slows walking");
        }

        [Test]
        public void SlopeSpeedCap_AcrossTheSlope_NoCap()
        {
            Vector3 normal = new Vector3(0f, 0.85f, 0.53f).normalized; // slope rising toward −Z
            Assert.IsTrue(float.IsPositiveInfinity(WalkMath.SlopeSpeedCap(normal, Vector3.right, 0.5f)));
        }

        [Test]
        public void SlopeSpeedCap_InvalidNormal_NoCap()
        {
            Assert.IsTrue(float.IsPositiveInfinity(WalkMath.SlopeSpeedCap(new Vector3(float.NaN, 1f, 0f), Vector3.forward, 0.5f)));
            Assert.IsTrue(float.IsPositiveInfinity(WalkMath.SlopeSpeedCap(Vector3.right, Vector3.forward, 0.5f)), "a wall is not ground");
        }
    }
}
