#if UNITY_EDITOR
using System.Collections;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    public sealed class IntroHandsTests
    {
        private Scene scene;
        private GameObject rig;
        private InputGatewayAnchor anchor;
        private InputGateway previous;

        [UnityTest]
        public IEnumerator WatchOnly_LocksHandsAndButtons_LeavesHeadTrackedAndRestoresOnUnload()
        {
            rig = new GameObject("Intro test rig");
            yield return SceneManager.LoadSceneAsync("Intro", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("Intro");
            var director = Object.FindFirstObjectByType<IntroDirector>();
            anchor = (InputGatewayAnchor)new SerializedObject(director).FindProperty("gatewayAnchor").objectReferenceValue;
            previous = anchor.Gateway;
            var input = rig.AddComponent<InputGateway>();
            anchor.Set(input);
            input.SimulateHead(Vector3.up, Quaternion.identity);
            input.SimulateHand(Hand.Left, Vector3.one, Quaternion.identity, 1f, 1f, true);
            yield return null;
            Assert.IsTrue(input.WatchOnly);
            Assert.IsTrue(input.IsVisualHidden(Hand.Right));
            Assert.IsFalse(input.GetHand(Hand.Left).Primary);
            Assert.IsFalse(input.GetHand(Hand.Left).GripHeld);
            Assert.AreEqual(Vector3.up, input.HeadPose.position);
            var hands = Object.FindFirstObjectByType<IntroHandsDirector>();
            var so = new SerializedObject(hands);
            Transform radio = (Transform)so.FindProperty("radio").objectReferenceValue;
            Transform button = (Transform)so.FindProperty("button").objectReferenceValue;
            float start = radio.position.y;
            Vector3 rest = button.localPosition;
            var left = (Transform)so.FindProperty("left").objectReferenceValue;
            var right = (Transform)so.FindProperty("right").objectReferenceValue;
            Assert.IsNotNull(left.GetComponent<Animator>(), "Player pose sampling requires a root Animator");
            Assert.IsNotNull(right.GetComponent<Animator>(), "Player pose sampling requires a root Animator");
            hands.Sample(2.25f);
            Assert.AreEqual(start, radio.position.y, .001f);
            var grip = radio.InverseTransformPoint(left.position);
            var support = radio.InverseTransformPoint(right.position);
            Assert.Less(support.y, grip.y, "the lower hand supports the set");
            foreach (float t in new[] { 2.6f, 3.2f, 3.8f, 5.5f, 9f, 17f })
            {
                hands.Sample(t);
                Assert.Less(Vector3.Distance(grip, radio.InverseTransformPoint(left.position)), .001f);
                Assert.Less(Vector3.Distance(support, radio.InverseTransformPoint(right.position)), .001f);
            }
            hands.Sample(ChapterTimelines.ClickAt);
            Assert.Greater(radio.position.y, start + .25f);
            Assert.AreNotEqual(rest, button.localPosition);
            var thumb = (Transform)so.FindProperty("thumb").objectReferenceValue;
            var tip = thumb.Find("Thumb_03.L");
            foreach (float t in new[] { ChapterTimelines.ClickAt, ChapterTimelines.StaticAt, ChapterTimelines.VoiceAt })
            {
                hands.Sample(t);
                foreach (var side in new[] { "L", "R" })
                {
                    var middle = System.Array.Find(hands.GetComponentsInChildren<Transform>(), b => b.name == "Middle_03." + side);
                    Assert.IsNotNull(middle);
                    Vector3 finger = radio.InverseTransformPoint(middle.TransformPoint(Vector3.up * .018f));
                    Assert.Less(Mathf.Abs(finger.x), .092f);
                    Assert.That(finger.z, Is.InRange(-.043f, -.027f), "finger pads wrap the back of the cabinet");
                }
                Assert.Less(Vector3.Distance(tip.TransformPoint(Vector3.up * .020f), button.position), .013f);
            }
            Assert.IsNull(hands.transform.Find("Forearm_L"));
            Assert.IsNull(hands.transform.Find("Forearm_R"));
            yield return SceneManager.UnloadSceneAsync(scene);
            Assert.IsFalse(input.WatchOnly);
            Assert.IsTrue(input.GetHand(Hand.Left).Primary);
        }

        [UnityTest]
        public IEnumerator BowLantern_OnlyTheSuspendedModelSwings()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/BoatRig.prefab");
            var post = Object.Instantiate(prefab.transform.Find("Boat/LanternPost").gameObject);
            try
            {
                var bail = post.GetComponentInChildren<Boat.BowLantern>();
                var start = post.transform.position;
                yield return null;
                var rotation = bail.transform.localRotation;
                yield return new WaitForSeconds(.16f);
                Assert.AreNotEqual(rotation, bail.transform.localRotation);
                Assert.AreEqual(start, post.transform.position);
                Assert.Less(Quaternion.Angle(Quaternion.identity, bail.transform.localRotation), 5.1f);
            }
            finally { Object.Destroy(post); }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (anchor != null) anchor.Set(previous);
            if (rig != null) Object.Destroy(rig);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif
