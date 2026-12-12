using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Shore.Tests
{
    /// <summary>02-gameplay.md 4b "On foot" and 07-comfort.md: walk 1.4 m/s, 7 m/s², radial dead zone 0.15, head-relative.</summary>
    public sealed class WalkMathTests
    {
        private const float Tol = 1e-4f;
        private static readonly WalkParams P = WalkParams.Default;

        [Test]
        public void Default_MatchesDesignNumbers()
        {
            Assert.AreEqual(1.4f, P.MaxSpeed, Tol);
            Assert.AreEqual(7.0f, P.Acceleration, Tol);
            Assert.AreEqual(0.15f, P.DeadZone, Tol);
        }

        [Test]
        public void ApplyDeadZone_InsideDeadZone_ReturnsZero()
        {
            Assert.AreEqual(Vector2.zero, WalkMath.ApplyDeadZone(new Vector2(0.1f, 0.05f), 0.15f));
        }

        [Test]
        public void ApplyDeadZone_FullStick_ReturnsUnitLength()
        {
            Assert.AreEqual(1f, WalkMath.ApplyDeadZone(new Vector2(0f, 1f), 0.15f).magnitude, Tol);
        }

        [Test]
        public void ApplyDeadZone_OverUnitDiagonal_ClampedToOne()
        {
            Assert.AreEqual(1f, WalkMath.ApplyDeadZone(new Vector2(1f, 1f), 0.15f).magnitude, Tol);
        }

        [Test]
        public void ApplyDeadZone_JustPastEdge_StartsNearZero()
        {
            float m = WalkMath.ApplyDeadZone(new Vector2(0.16f, 0f), 0.15f).magnitude;
            Assert.Less(m, 0.02f, "rescaled: no jump to a large value at the dead-zone edge");
        }

        [Test]
        public void ApplyDeadZone_NaN_ReturnsZero()
        {
            Assert.AreEqual(Vector2.zero, WalkMath.ApplyDeadZone(new Vector2(float.NaN, 1f), 0.15f));
        }

        [Test]
        public void DesiredVelocity_FullForwardHeadYaw0_IsPlusZAtMaxSpeed()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(0f, 1f), 0f, P);
            Assert.AreEqual(0f, v.x, Tol);
            Assert.AreEqual(0f, v.y, Tol);
            Assert.AreEqual(1.4f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_HeadYaw90_ForwardIsPlusX()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(0f, 1f), 90f, P);
            Assert.AreEqual(1.4f, v.x, Tol);
            Assert.AreEqual(0f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_StickRightHeadYaw0_IsPlusX()
        {
            Vector3 v = WalkMath.DesiredVelocity(new Vector2(1f, 0f), 0f, P);
            Assert.AreEqual(1.4f, v.x, Tol);
            Assert.AreEqual(0f, v.z, Tol);
        }

        [Test]
        public void DesiredVelocity_NeverAboveMaxSpeed()
        {
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                Vector2 stick = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.5f;
                Assert.LessOrEqual(WalkMath.DesiredVelocity(stick, i * 7f, P).magnitude, 1.4f + Tol);
            }
        }

        [Test]
        public void StepVelocity_FromRest_ReachesFullSpeedIn02Seconds()
        {
            // 07-comfort.md: 0 → full speed in 0.2 s; 72 Hz frames.
            Vector3 desired = new Vector3(0f, 0f, 1.4f);
            Vector3 v = Vector3.zero;
            float dt = 1f / 72f;
            int frames = 0;
            while (v.magnitude < 1.4f - Tol && frames < 1000)
            {
                Vector3 next = WalkMath.StepVelocity(v, desired, P.Acceleration, dt);
                Assert.LessOrEqual((next - v).magnitude / dt, 7f + 1e-2f, "acceleration cap");
                v = next;
                frames++;
            }
            Assert.AreEqual(0.2f, frames * dt, dt + Tol);
        }

        [Test]
        public void StepVelocity_StickReleased_StopsIn02Seconds()
        {
            Vector3 v = new Vector3(1.4f, 0f, 0f);
            float dt = 1f / 72f;
            for (int i = 0; i < 15; i++)
            {
                v = WalkMath.StepVelocity(v, Vector3.zero, P.Acceleration, dt);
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
    }
}
