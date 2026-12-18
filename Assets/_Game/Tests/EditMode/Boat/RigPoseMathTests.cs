using MyVrGame.Boat;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    // 07-comfort.md "Hard rules": rig follows boat position + yaw only, rigidly; rig yaw delta = boat yaw delta,
    // position offset constant; pitch/roll/heave 0 with "Boat motion" None; Subtle = 12.5 % pitch/roll, <= 1 deg, <= 1.5 cm.
    // "Recenter and height": head at the seat's eye point, facing the boat's forward.
    public sealed class RigPoseMathTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void BoatVignette_IgnoresWaves_EasesInForEitherTurn_AndClearsAfterStopping()
        {
            const float dt = 1f / 72f;
            Assert.Zero(RigPoseMath.BoatVignetteShare(0f, 2f, -20f, dt));
            float forward = RigPoseMath.BoatVignetteShare(0f, 2.5f, 0f, dt);
            Assert.That(forward, Is.InRange(.06f, .08f));
            Assert.AreEqual(forward, RigPoseMath.BoatVignetteShare(0f, 0f, -30f, dt));
            float value = 0f;
            for (int i = 0; i < 15; i++) value = RigPoseMath.BoatVignetteShare(value, 0f, 30f, dt);
            Assert.AreEqual(1f, value);
            for (int i = 0; i < 29; i++) value = RigPoseMath.BoatVignetteShare(value, 0f, 0f, dt);
            Assert.Zero(value);
        }

        [Test]
        public void Yaw_OfYawOnlyRotation_ReturnsAngle()
        {
            Assert.AreEqual(37f, RigPoseMath.Yaw(Quaternion.Euler(0f, 37f, 0f)), 1e-3f);
            Assert.AreEqual(-120f, RigPoseMath.Yaw(Quaternion.Euler(0f, 240f, 0f)), 1e-3f);
        }

        [Test]
        public void Yaw_WithPitchAndRoll_IgnoresThem()
        {
            Assert.AreEqual(25f, RigPoseMath.Yaw(Quaternion.Euler(5f, 25f, -8f)), 0.5f);
        }

        [Test]
        public void FollowPose_BoatRolledAndPitched_RigGetsYawOnly()
        {
            Quaternion boat = Quaternion.Euler(6f, 40f, -10f);
            RigPoseMath.FollowPose(new Vector3(3f, 0.2f, -4f), boat, new Vector3(0f, 0.3f, -0.4f), 0.9f,
                out Vector3 pos, out Quaternion rot);
            Vector3 up = rot * Vector3.up;
            Assert.AreEqual(1f, up.y, Eps, "rig must stay level (no pitch/roll)");
            Assert.AreEqual(RigPoseMath.Yaw(boat), RigPoseMath.Yaw(rot), 1e-3f);
            Assert.AreEqual(0.9f, pos.y, Eps, "no heave: rig height is the rest eye height");
        }

        [Test]
        public void FollowPose_BoatYawChanges_RigYawDeltaEqualsBoatYawDelta()
        {
            Vector3 seat = new Vector3(0f, 0.3f, -0.4f);
            RigPoseMath.FollowPose(Vector3.zero, Quaternion.Euler(0f, 10f, 0f), seat, 0.9f, out _, out Quaternion r0);
            RigPoseMath.FollowPose(Vector3.zero, Quaternion.Euler(2f, 33f, 1f), seat, 0.9f, out _, out Quaternion r1);
            Assert.AreEqual(23f, Mathf.DeltaAngle(RigPoseMath.Yaw(r0), RigPoseMath.Yaw(r1)), 0.2f);
        }

        [Test]
        public void FollowPose_BoatMoves_SeatOffsetInBoatFrameIsConstant()
        {
            Vector3 seat = new Vector3(0.1f, 0.3f, -0.4f);
            Quaternion yaw = Quaternion.Euler(0f, 70f, 0f);
            Vector3 boatPos = new Vector3(12f, 0.05f, 7f);
            RigPoseMath.FollowPose(boatPos, yaw, seat, 0.9f, out Vector3 pos, out _);
            Vector3 local = Quaternion.Inverse(yaw) * (pos - boatPos);
            Assert.AreEqual(seat.x, local.x, Eps);
            Assert.AreEqual(seat.z, local.z, Eps);
        }

        [Test]
        public void FollowPose_BoatRolls_SeatDoesNotSwaySideways()
        {
            Vector3 seat = new Vector3(0f, 0.5f, 0f);
            RigPoseMath.FollowPose(Vector3.zero, Quaternion.identity, seat, 0.9f, out Vector3 a, out _);
            RigPoseMath.FollowPose(Vector3.zero, Quaternion.Euler(0f, 0f, 2f), seat, 0.9f, out Vector3 b, out _);
            Assert.AreEqual(0f, (a - b).magnitude, Eps);
        }

        [Test]
        public void RecenterOffset_PutsHeadAtOriginFacingForward()
        {
            Vector3 head = new Vector3(0.3f, 1.25f, -0.2f);
            Quaternion headRot = Quaternion.Euler(10f, 75f, 3f);
            RigPoseMath.RecenterOffset(head, headRot, out Vector3 offPos, out Quaternion offRot);
            Vector3 headAfter = offPos + offRot * head;
            Quaternion headRotAfter = offRot * headRot;
            Assert.AreEqual(0f, headAfter.magnitude, Eps);
            Assert.AreEqual(0f, RigPoseMath.Yaw(headRotAfter), 0.5f);
            Assert.AreEqual(1f, (offRot * Vector3.up).y, Eps, "offset is yaw-only");
        }

        [Test]
        public void FollowHeight_StepUp_GlidesAtMaxSpeed()
        {
            // 07-comfort.md "Eye height on foot": a 0.14 m sill or step rises at ≤ 0.6 m/s, not in one frame.
            float y = RigPoseMath.FollowHeight(0f, 0.14f, 0.6f, 0.35f, 1f / 72f);
            Assert.AreEqual(0.6f / 72f, y, Eps);
        }

        [Test]
        public void FollowHeight_ReachesTargetAndStays()
        {
            float y = 0f;
            for (int i = 0; i < 72; i++)
            {
                y = RigPoseMath.FollowHeight(y, 0.14f, 0.6f, 0.35f, 1f / 72f);
            }
            Assert.AreEqual(0.14f, y, Eps);
        }

        [Test]
        public void FollowHeight_NeverLagsMoreThanMaxLag()
        {
            Assert.AreEqual(0.65f, RigPoseMath.FollowHeight(0f, 1f, 0.6f, 0.35f, 1f / 72f), Eps);
            Assert.AreEqual(0.35f, RigPoseMath.FollowHeight(1f, 0f, 0.6f, 0.35f, 1f / 72f), Eps);
        }

        [Test]
        public void FollowHeight_NaNTarget_KeepsCurrent()
        {
            Assert.AreEqual(0.9f, RigPoseMath.FollowHeight(0.9f, float.NaN, 0.6f, 0.35f, 1f / 72f), Eps);
            Assert.AreEqual(0f, RigPoseMath.FollowHeight(float.NaN, float.PositiveInfinity, 0.6f, 0.35f, 1f / 72f), Eps);
        }

        [Test]
        public void FollowHeight_ZeroDt_Holds()
        {
            Assert.AreEqual(0.2f, RigPoseMath.FollowHeight(0.2f, 0.3f, 0.6f, 0.35f, 0f), Eps);
        }

        [Test]
        public void FollowHeight_NaNCurrent_SnapsToTarget()
        {
            Assert.AreEqual(0.76f, RigPoseMath.FollowHeight(float.NaN, 0.76f, 0.6f, 0.35f, 1f / 72f), Eps);
        }

        [Test]
        public void PassedTilt_None_IsZero()
        {
            Assert.AreEqual(0f, RigPoseMath.PassedTilt(5f, false), Eps);
            Assert.AreEqual(0f, RigPoseMath.PassedHeave(0.1f, false), Eps);
        }

        [Test]
        public void PassedTilt_Subtle_EighthAndClampedTo1Degree()
        {
            Assert.AreEqual(0.5f, RigPoseMath.PassedTilt(4f, true), Eps);
            Assert.AreEqual(-1f, RigPoseMath.PassedTilt(-20f, true), Eps);
        }

        [Test]
        public void PassedHeave_Subtle_ClampedTo15Millimeters()
        {
            Assert.AreEqual(0.015f, RigPoseMath.PassedHeave(0.2f, true), Eps);
            Assert.AreEqual(-0.005f, RigPoseMath.PassedHeave(-0.01f, true), Eps);
        }
    }
}
