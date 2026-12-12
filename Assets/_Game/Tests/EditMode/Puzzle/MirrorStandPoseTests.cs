using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>The swivel-stand visual shows exactly the normal the mirror puzzle uses, with a yoke that only yaws.</summary>
    public sealed class MirrorStandPoseTests
    {
        private static readonly Vector3 Rest = Vector3.forward;

        [TestCase(0f, 0f)]
        [TestCase(60f, 0f)]
        [TestCase(-120f, 30f)]
        [TestCase(179f, -50f)]
        [TestCase(45f, 80f)]
        public void Solve_TurnedRestNormalEqualsWanted(float yawDeg, float pitchDeg)
        {
            Vector3 wanted = Quaternion.Euler(pitchDeg, yawDeg, 0f) * Rest;
            MirrorStandPose.Solve(Rest, wanted, Quaternion.identity, out Quaternion yaw, out Quaternion tilt);
            Vector3 shown = tilt * yaw * Rest;
            Assert.Less(Vector3.Angle(shown, wanted), 0.05f);
        }

        [TestCase(150f, 20f)]
        [TestCase(-90f, -60f)]
        public void Solve_YokeTurnsOnlyAboutUp(float yawDeg, float pitchDeg)
        {
            Vector3 wanted = Quaternion.Euler(pitchDeg, yawDeg, 0f) * Rest;
            MirrorStandPose.Solve(Rest, wanted, Quaternion.identity, out Quaternion yaw, out _);
            Assert.AreEqual(1f, Vector3.Dot(yaw * Vector3.up, Vector3.up), 1e-4f, "yoke stays upright");
        }

        [Test]
        public void Solve_TiltAxisIsHorizontal_SoTheHeadPivotsOnTheKnobs()
        {
            Vector3 wanted = Quaternion.Euler(35f, 70f, 0f) * Rest;
            MirrorStandPose.Solve(Rest, wanted, Quaternion.identity, out _, out Quaternion tilt);
            tilt.ToAngleAxis(out float angle, out Vector3 axis);
            Assert.AreEqual(35f, angle, 0.05f);
            Assert.AreEqual(0f, axis.y, 1e-3f);
        }

        [Test]
        public void Solve_StraightUp_KeepsThePreviousYaw()
        {
            Quaternion previous = Quaternion.AngleAxis(40f, Vector3.up);
            MirrorStandPose.Solve(Rest, Vector3.up, previous, out Quaternion yaw, out Quaternion tilt);
            Assert.AreEqual(1f, Mathf.Abs(Quaternion.Dot(previous, yaw)), 1e-5f);
            Assert.Less(Vector3.Angle(tilt * yaw * Rest, Vector3.up), 0.05f);
        }
    }
}
