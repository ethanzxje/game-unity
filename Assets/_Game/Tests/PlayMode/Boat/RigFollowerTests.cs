using System.Collections;
using System.Reflection;
using MyVrGame.Boat;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Boat.Tests
{
    // 07-comfort.md "Hard rules": RigFollower copies the boat's position and yaw rigidly in LateUpdate (rig yaw delta =
    // boat yaw delta, position offset constant), no pitch/roll/heave with "Boat motion" None.
    // "Recenter and height": recenter only at start, on an explicit recenter and on resume, each behind the 0.2 s fade.
    public sealed class RigFollowerTests
    {
        private GameObject boat;
        private GameObject rig;
        private GameObject faderGo;
        private BoatSeatAnchor anchor;
        private VoidEventChannel recenter;
        private BoolEventChannel pause;
        private RigFollower follower;
        private Transform head;
        private ScreenFader fader;

        private static void Set(object target, string field, object value)
        {
            FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "missing field " + field);
            f.SetValue(target, value);
        }

        [SetUp]
        public void SetUp()
        {
            anchor = ScriptableObject.CreateInstance<BoatSeatAnchor>();
            recenter = ScriptableObject.CreateInstance<VoidEventChannel>();
            pause = ScriptableObject.CreateInstance<BoolEventChannel>();

            boat = new GameObject("Boat");
            boat.SetActive(false);
            boat.transform.SetPositionAndRotation(new Vector3(2f, 0f, -3f), Quaternion.Euler(0f, 30f, 0f));
            var seatGo = new GameObject("Seat");
            seatGo.transform.SetParent(boat.transform, false);
            seatGo.transform.localPosition = new Vector3(0f, 0.3f, -0.4f);
            BoatSeat seat = seatGo.AddComponent<BoatSeat>();
            Set(seat, "anchor", anchor);
            Set(seat, "boat", boat.transform);

            rig = new GameObject("XRRig");
            rig.SetActive(false);
            var offset = new GameObject("RecenterOffset");
            offset.transform.SetParent(rig.transform, false);
            var headGo = new GameObject("CenterEyeAnchor");
            headGo.transform.SetParent(offset.transform, false);
            // Tracked head: off the tracking origin, turned 50° in the chair, 1.2 m high (standing-ish player).
            headGo.transform.SetLocalPositionAndRotation(new Vector3(0.2f, 1.2f, 0.1f), Quaternion.Euler(0f, 50f, 0f));
            head = headGo.transform;

            faderGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fader = faderGo.AddComponent<ScreenFader>();
            fader.SetAlpha(1f);

            follower = rig.AddComponent<RigFollower>();
            Set(follower, "seatAnchor", anchor);
            Set(follower, "recenterOffset", offset.transform);
            Set(follower, "head", head);
            Set(follower, "fader", fader);
            Set(follower, "recenterRequested", recenter);
            Set(follower, "pauseChanged", pause);

            boat.SetActive(true);
            rig.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(rig);
            Object.Destroy(boat);
            Object.Destroy(faderGo);
            Object.Destroy(anchor);
            Object.Destroy(recenter);
            Object.Destroy(pause);
        }

        [UnityTest]
        public IEnumerator Start_RecentersOnce_HeadOnSeatEyePointFacingBoatForward()
        {
            yield return null;
            yield return null;
            Assert.AreEqual(1, follower.RecenterCount, "exactly one recenter at start");
            Vector3 seatWorld = boat.transform.TransformPoint(new Vector3(0f, 0.3f, -0.4f));
            Assert.AreEqual(seatWorld.x, head.position.x, 1e-3f);
            Assert.AreEqual(seatWorld.z, head.position.z, 1e-3f);
            Assert.AreEqual(0.9f, head.position.y, 1e-3f, "eye 0.9 m above the water");
            Assert.AreEqual(RigPoseMath.Yaw(boat.transform.rotation), RigPoseMath.Yaw(head.rotation), 0.01f);
        }

        [UnityTest]
        public IEnumerator BoatMoves_RigYawDeltaEqualsBoatYawDelta_OffsetConstant_NoTilt()
        {
            yield return null;
            yield return null;
            Vector3 offset0 = Quaternion.Inverse(Quaternion.Euler(0f, RigPoseMath.Yaw(boat.transform.rotation), 0f)) *
                              (rig.transform.position - boat.transform.position);
            float rigYaw0 = RigPoseMath.Yaw(rig.transform.rotation);
            float boatYaw0 = RigPoseMath.Yaw(boat.transform.rotation);
            for (int i = 1; i <= 30; i++)
            {
                // Boat drifts, turns, rolls and pitches (physical motion); the rig must get position + yaw only.
                boat.transform.SetPositionAndRotation(
                    new Vector3(2f + 0.05f * i, 0.02f * Mathf.Sin(i), -3f + 0.08f * i),
                    Quaternion.Euler(3f * Mathf.Sin(i * 0.7f), 30f + 2f * i, 5f * Mathf.Cos(i * 0.5f)));
                yield return null;
                float boatDelta = Mathf.DeltaAngle(boatYaw0, RigPoseMath.Yaw(boat.transform.rotation));
                float rigDelta = Mathf.DeltaAngle(rigYaw0, RigPoseMath.Yaw(rig.transform.rotation));
                Assert.AreEqual(boatDelta, rigDelta, 0.01f, "rig yaw delta = boat yaw delta (frame " + i + ")");
                Vector3 offset = Quaternion.Inverse(Quaternion.Euler(0f, RigPoseMath.Yaw(boat.transform.rotation), 0f)) *
                                 (rig.transform.position - boat.transform.position);
                Assert.AreEqual(offset0.x, offset.x, 1e-3f, "seat offset constant (x)");
                Assert.AreEqual(offset0.z, offset.z, 1e-3f, "seat offset constant (z)");
                Assert.AreEqual(0.9f, rig.transform.position.y, 1e-4f, "no heave");
                Assert.AreEqual(1f, (rig.transform.rotation * Vector3.up).y, 1e-5f, "no pitch/roll on the rig");
                Assert.AreEqual(Vector2.zero, follower.CameraPitchRoll, "camera pitch/roll 0 with Boat motion None");
            }
            Assert.AreEqual(1, follower.RecenterCount, "boat motion never recenters");
        }

        private IEnumerator StartAndFadeIn()
        {
            yield return null;
            yield return null;
            Assert.AreEqual(1, follower.RecenterCount);
            // The first scene has faded in (GameFlow's job in game).
            fader.SetAlpha(0f);
        }

        [UnityTest]
        public IEnumerator RecenterOnlyOnRequestAndResume_BehindFade()
        {
            yield return StartAndFadeIn();

            pause.Raise(true);
            yield return null;
            Assert.AreEqual(1, follower.RecenterCount, "pausing does not recenter");

            pause.Raise(false);
            Assert.IsTrue(follower.IsRecentering, "resume recenters behind the fade");
            yield return new WaitWhile(() => follower.IsRecentering);
            Assert.AreEqual(2, follower.RecenterCount);

            // Player turns in the chair, then asks for a recenter.
            head.localRotation = Quaternion.Euler(0f, -70f, 0f);
            recenter.Raise();
            Assert.IsTrue(follower.IsRecentering);
            float t0 = Time.realtimeSinceStartup;
            yield return new WaitWhile(() => follower.IsRecentering);
            Assert.AreEqual(3, follower.RecenterCount);
            Assert.GreaterOrEqual(Time.realtimeSinceStartup - t0, 0.35f, "fade out + in (0.2 s each)");
            Assert.AreEqual(RigPoseMath.Yaw(boat.transform.rotation), RigPoseMath.Yaw(head.rotation), 0.01f);

            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            Assert.AreEqual(3, follower.RecenterCount, "no continuous recentering");
            Assert.AreEqual(0f, fader.Alpha, 1e-6f, "view restored after the recenter fade");
        }

        [UnityTest]
        public IEnumerator RecenterDuringMemory_DoesNotRestoreTheCutOpacity()
        {
            yield return StartAndFadeIn();
            foreach (float opacity in new[] { .275f, .55f })
            {
                yield return fader.FadeTo(opacity, .1f, ScreenFader.Layer.Cut);
                recenter.Raise();
                Assert.IsTrue(follower.IsRecentering);
                yield return fader.FadeTo(0f, .15f, ScreenFader.Layer.Cut);
                yield return new WaitWhile(() => follower.IsRecentering);
                Assert.AreEqual(0f, fader.ViewAlpha);
            }
        }

        [UnityTest]
        public IEnumerator RecenterDuringSceneFade_OnlyMovesAtBlack_LeavesSceneInControl()
        {
            yield return StartAndFadeIn();
            int before = follower.RecenterCount;
            fader.SetAlpha(.6f);
            recenter.Raise();
            Assert.AreEqual(before, follower.RecenterCount);
            fader.SetAlpha(0f);
            yield return new WaitUntil(() => follower.RecenterCount > before);
            Assert.AreEqual(1f, fader.ViewAlpha);
            yield return new WaitWhile(() => follower.IsRecentering);
            Assert.Zero(fader.ViewAlpha);
            recenter.Raise();
            yield return fader.FadeTo(1f, .1f);
            yield return new WaitWhile(() => follower.IsRecentering);
            Assert.AreEqual(1f, fader.ViewAlpha);
        }

        [UnityTest]
        public IEnumerator UnloadingSeat_DoesNotLeaveTheHorizonTilted()
        {
            yield return StartAndFadeIn();
            follower.BoatMotion = BoatMotionInView.Subtle;
            boat.transform.rotation = Quaternion.Euler(5f, 30f, -8f);
            yield return null;
            Assert.Greater(Vector3.Angle(rig.transform.up, Vector3.up), .5f);
            boat.SetActive(false);
            yield return null;
            Assert.Less(Vector3.Angle(rig.transform.up, Vector3.up), .01f);
            Assert.AreEqual(30f, RigPoseMath.Yaw(rig.transform.rotation), .01f);
        }

        [UnityTest]
        public IEnumerator RecenterDuringRecenter_RunsOnceMoreAfterIt()
        {
            yield return StartAndFadeIn();
            recenter.Raise();
            yield return null;
            head.localRotation = Quaternion.Euler(0f, 80f, 0f);
            recenter.Raise();
            yield return new WaitWhile(() => follower.IsRecentering);
            Assert.AreEqual(3, follower.RecenterCount, "the queued request ran after the first");
            Assert.AreEqual(RigPoseMath.Yaw(boat.transform.rotation), RigPoseMath.Yaw(head.rotation), 0.01f);
            Assert.AreEqual(0f, fader.Alpha, 1e-6f);
        }

        [UnityTest]
        public IEnumerator RecenterWhileSceneFadeIsBlack_AppliesWithoutFadingIn()
        {
            yield return StartAndFadeIn();
            fader.SetAlpha(1f); // a scene change holds the view black
            recenter.Raise();
            Assert.AreEqual(2, follower.RecenterCount, "applied at once under the black");
            Assert.IsFalse(follower.IsRecentering);
            yield return null;
            Assert.AreEqual(1f, fader.Alpha, 1e-6f, "the scene fade keeps owning the fader");
        }

        [UnityTest]
        public IEnumerator DisabledMidFade_ViewIsNotLeftBlack()
        {
            yield return StartAndFadeIn();
            recenter.Raise();
            yield return null;
            Assert.Greater(fader.Alpha, 0f);
            follower.enabled = false;
            Assert.AreEqual(0f, fader.Alpha, 1e-6f, "alpha restored to where the recenter fade started");
        }

        [UnityTest]
        public IEnumerator SubtleMotion_PassesEighthTiltCappedAt1Degree()
        {
            yield return StartAndFadeIn();
            follower.BoatMotion = BoatMotionInView.Subtle;
            boat.transform.rotation = Quaternion.Euler(4f, 30f, 0f);
            yield return null;
            Assert.AreEqual(0.5f, follower.CameraPitchRoll.x, 0.05f, "12.5 % of 4 deg pitch");
            boat.transform.rotation = Quaternion.Euler(0f, 30f, -20f);
            yield return null;
            Assert.AreEqual(-1f, follower.CameraPitchRoll.y, 0.05f, "roll capped at 1 deg");
            follower.BoatMotion = BoatMotionInView.None;
            yield return null;
            Assert.AreEqual(Vector2.zero, follower.CameraPitchRoll);
            Assert.AreEqual(1f, (rig.transform.rotation * Vector3.up).y, 1e-5f);
        }
    }
}
