using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Paddle.Tests
{
    /// <summary>PaddleGripMath against 07-comfort.md "Limits" (ghost 30 mm, release 300 mm) and skill vr-hands step 2.</summary>
    public sealed class PaddleGripMathTests
    {
        [Test]
        public void Evaluate_Separation_HoldsThenGhostThenReleases()
        {
            Assert.AreEqual(GripSeparation.Hold, PaddleGripMath.Evaluate(0.029f, 0.03f, 0.3f));
            Assert.AreEqual(GripSeparation.Ghost, PaddleGripMath.Evaluate(0.031f, 0.03f, 0.3f));
            Assert.AreEqual(GripSeparation.Ghost, PaddleGripMath.Evaluate(0.299f, 0.03f, 0.3f));
            Assert.AreEqual(GripSeparation.Release, PaddleGripMath.Evaluate(0.301f, 0.03f, 0.3f));
        }

        [Test]
        public void ShaftCoordinate_ClampsToTheGrippablePart()
        {
            Assert.AreEqual(0.9f, PaddleGripMath.ShaftCoordinate(new Vector3(0.05f, 0.9f, -0.02f), 0.5f, 1.42f), 1e-6f);
            Assert.AreEqual(0.5f, PaddleGripMath.ShaftCoordinate(new Vector3(0f, 0.1f, 0f), 0.5f, 1.42f), 1e-6f, "not on the blade");
            Assert.AreEqual(1.42f, PaddleGripMath.ShaftCoordinate(new Vector3(0f, 2f, 0f), 0.5f, 1.42f), 1e-6f);
        }

        [Test]
        public void SignedAngleAbout_TurnAboutTheAxis_IsSignedAndIgnoresTheAxisComponent()
        {
            Vector3 axis = Vector3.up;
            Vector3 from = Vector3.forward;
            Vector3 to = Quaternion.AngleAxis(25f, axis) * Vector3.forward + axis * 0.7f;

            Assert.AreEqual(25f * Mathf.Deg2Rad, PaddleGripMath.SignedAngleAbout(axis, from, to), 1e-4f);
            Assert.AreEqual(-25f * Mathf.Deg2Rad, PaddleGripMath.SignedAngleAbout(axis, to, from), 1e-4f);
            Assert.AreEqual(0f, PaddleGripMath.SignedAngleAbout(axis, from, axis), 0f, "no component in the plane: no NaN");
        }

        [Test]
        public void PdAcceleration_ConvergesWithoutOvershootAt72And144Hz()
        {
            foreach (float dt in new[] { 1f / 72f, 1f / 144f })
            {
                float angle = 0.5f, rate = 0f, overshoot = 0f;
                for (int i = 0; i < Mathf.RoundToInt(0.5f / dt); i++)
                {
                    rate += PaddleGripMath.PdAcceleration(-angle, rate, 25f, 1f, 3000f) * dt;
                    angle += rate * dt;
                    overshoot = Mathf.Min(overshoot, angle);
                }
                Assert.AreEqual(0f, angle, 0.01f, "settled within 0.5 s at dt " + dt);
                Assert.Greater(overshoot, -0.03f, "critically damped at dt " + dt);
            }
        }

        [Test]
        public void PdAcceleration_IsClampedAndFiniteAtZero()
        {
            Assert.AreEqual(3000f, PaddleGripMath.PdAcceleration(100f, 0f, 25f, 1f, 3000f), 0f);
            Assert.AreEqual(0f, PaddleGripMath.PdAcceleration(0f, 0f, 25f, 1f, 3000f), 0f);
        }

        [Test]
        public void RotationError_TakesTheShortestArcForQAndMinusQ()
        {
            Quaternion current = Quaternion.Euler(10f, 20f, 30f);
            Quaternion target = Quaternion.AngleAxis(40f, Vector3.up) * current;
            Quaternion negated = new Quaternion(-target.x, -target.y, -target.z, -target.w);

            Vector3 a = PaddleGripMath.RotationError(current, target);
            Vector3 b = PaddleGripMath.RotationError(current, negated);

            Assert.AreEqual(40f * Mathf.Deg2Rad, a.magnitude, 1e-3f);
            Assert.AreEqual(0f, (a - b).magnitude, 1e-3f);
            Assert.AreEqual(0f, Vector3.Angle(a, Vector3.up), 0.1f);
            Assert.AreEqual(Vector3.zero, PaddleGripMath.RotationError(current, current));
        }
    }
}
