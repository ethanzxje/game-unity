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
    // 07-comfort.md: the rig is never moved against the player's intent; scene changes and recenters behind a fade.
    // Lamp room: without a boat seat the rig stands at the registered PlayerSpawnPoint (eye height, yaw only),
    // taken over only while the view is black.
    public sealed class RigFollowerSpawnTests
    {
        private GameObject rig;
        private GameObject faderGo;
        private GameObject spawnGo;
        private GameObject lookGo;
        private BoatSeatAnchor seatAnchor;
        private PlayerSpawnAnchor spawnAnchor;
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
            seatAnchor = ScriptableObject.CreateInstance<BoatSeatAnchor>();
            spawnAnchor = ScriptableObject.CreateInstance<PlayerSpawnAnchor>();
            recenter = ScriptableObject.CreateInstance<VoidEventChannel>();
            pause = ScriptableObject.CreateInstance<BoolEventChannel>();

            rig = new GameObject("XRRig");
            rig.SetActive(false);
            rig.transform.position = new Vector3(5f, 0f, 5f);
            var offset = new GameObject("RecenterOffset");
            offset.transform.SetParent(rig.transform, false);
            var headGo = new GameObject("CenterEyeAnchor");
            headGo.transform.SetParent(offset.transform, false);
            headGo.transform.SetLocalPositionAndRotation(new Vector3(0.2f, 1.2f, 0.1f), Quaternion.Euler(0f, 50f, 0f));
            head = headGo.transform;

            faderGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fader = faderGo.AddComponent<ScreenFader>();
            fader.SetAlpha(1f);

            follower = rig.AddComponent<RigFollower>();
            Set(follower, "seatAnchor", seatAnchor);
            Set(follower, "spawnAnchor", spawnAnchor);
            Set(follower, "recenterOffset", offset.transform);
            Set(follower, "head", head);
            Set(follower, "fader", fader);
            Set(follower, "recenterRequested", recenter);
            Set(follower, "pauseChanged", pause);
            rig.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(rig);
            Object.Destroy(faderGo);
            if (spawnGo != null)
            {
                Object.Destroy(spawnGo);
            }
            if (lookGo != null)
            {
                Object.Destroy(lookGo);
            }
            Object.Destroy(seatAnchor);
            Object.Destroy(spawnAnchor);
            Object.Destroy(recenter);
            Object.Destroy(pause);
        }

        private PlayerSpawnPoint MakeSpawn(Vector3 position, Vector3 lookAtPosition)
        {
            lookGo = new GameObject("Lens");
            lookGo.transform.position = lookAtPosition;
            spawnGo = new GameObject("Spawn_Point");
            spawnGo.SetActive(false);
            spawnGo.transform.position = position;
            PlayerSpawnPoint p = spawnGo.AddComponent<PlayerSpawnPoint>();
            Set(p, "anchor", spawnAnchor);
            Set(p, "lookAt", lookGo.transform);
            return p;
        }

        private IEnumerator StartAndFadeIn()
        {
            yield return null;
            yield return null;
            Assert.AreEqual(1, follower.RecenterCount);
            fader.SetAlpha(0f);
        }

        private void AssertHeadAtSpawnEyeFacingLens()
        {
            Vector3 eye = spawnGo.transform.position + Vector3.up * 1.6f;
            Assert.AreEqual(eye.x, head.position.x, 1e-3f);
            Assert.AreEqual(eye.y, head.position.y, 1e-3f);
            Assert.AreEqual(eye.z, head.position.z, 1e-3f);
            Vector3 toLens = lookGo.transform.position - spawnGo.transform.position;
            float lensYaw = Mathf.Atan2(toLens.x, toLens.z) * Mathf.Rad2Deg;
            Assert.AreEqual(0f, Mathf.DeltaAngle(lensYaw, RigPoseMath.Yaw(head.rotation)), 0.05f);
            Assert.AreEqual(1f, (rig.transform.rotation * Vector3.up).y, 1e-5f, "no pitch/roll on the rig");
        }

        [UnityTest]
        public IEnumerator SpawnRegisteredWhileBlack_PlacesAndRecentersAtOnce()
        {
            yield return StartAndFadeIn();
            fader.SetAlpha(1f); // GameFlow holds the view black during the load
            MakeSpawn(new Vector3(0f, 20f, 1.25f), new Vector3(0f, 20f, 0f));
            spawnGo.SetActive(true);
            Assert.AreEqual(2, follower.RecenterCount, "recenter applied under the black");
            Assert.IsFalse(follower.IsRecentering, "no fade of its own: the scene fade owns the fader");
            yield return null;
            Assert.AreSame(spawnGo.GetComponent<PlayerSpawnPoint>(), follower.PlacedSpawn);
            AssertHeadAtSpawnEyeFacingLens();
            Assert.AreEqual(1f, fader.Alpha, 1e-6f);
        }

        [UnityTest]
        public IEnumerator SpawnRegisteredInView_MovesOnlyBehindFade()
        {
            yield return StartAndFadeIn();
            Vector3 before = rig.transform.position;
            MakeSpawn(new Vector3(-3f, 0f, 2f), new Vector3(0f, 0f, 0f));
            spawnGo.SetActive(true);
            Assert.IsTrue(follower.IsRecentering, "placement runs behind a recenter fade");
            yield return null;
            Assert.Less(fader.Alpha, 1f);
            Assert.AreEqual(before.x, rig.transform.position.x, 1e-4f, "no move while the view is visible");
            Assert.AreEqual(before.z, rig.transform.position.z, 1e-4f);
            yield return new WaitWhile(() => follower.IsRecentering);
            yield return null;
            AssertHeadAtSpawnEyeFacingLens();
            Assert.AreEqual(0f, fader.Alpha, 1e-6f, "view restored after the move");
        }

        [UnityTest]
        public IEnumerator SpawnHeldEveryFrame_NoFurtherRecenters()
        {
            yield return StartAndFadeIn();
            fader.SetAlpha(1f);
            MakeSpawn(new Vector3(1f, 0f, 1f), new Vector3(0f, 0f, 0f));
            spawnGo.SetActive(true);
            fader.SetAlpha(0f);
            int count = follower.RecenterCount;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            Assert.AreEqual(count, follower.RecenterCount, "standing still never recenters");
            AssertHeadAtSpawnEyeFacingLens();
        }

        [UnityTest]
        public IEnumerator SpawnClearedWhileBlack_ReleasesSpot()
        {
            yield return StartAndFadeIn();
            fader.SetAlpha(1f);
            MakeSpawn(new Vector3(1f, 0f, 1f), new Vector3(0f, 0f, 0f));
            spawnGo.SetActive(true);
            yield return null;
            spawnGo.SetActive(false); // scene unloaded under the black
            Assert.IsNull(follower.PlacedSpawn);
            yield return null;
            Assert.AreEqual(0.9f, rig.transform.position.y, 1e-4f, "back to the no-seat eye height");
        }
    }
}
