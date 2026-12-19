using System.Collections;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// 02-gameplay.md "Feedback latency: blade crosses the surface → ripple, haptic and sound start ≤ 2 frames (28 ms)",
    /// on the shipped BoatRig prefab driven by RowingScript inside the real fixed-update loop, with the shipped
    /// OarFeedback (right oar) running on its own FixedUpdate: frames from the step whose physics put the blade in the water to
    /// the entry haptic, ripple and plunk. In the game OarBody and OarFeedback run in the same step (order 0, 50);
    /// here the test steps the rig after FixedUpdate, so it measures one fixed step more than the game has.
    /// </summary>
    public sealed class OarFeedbackLatencyTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const string RippleAnchorPath = "Assets/_Game/Data/Anchors/RippleAnchor.asset";
        private const string HapticChannelPath = "Assets/_Game/Data/Events/HapticRequested.asset";

        private Scene scene;
        private RippleAnchor anchor;
        private HapticRequestEventChannel haptics;
        private int hapticCount;
        private int leftHaptics;
        private int rightHaptics;
        private readonly object owner = new object();
        private float fixedDt;
        private float timeScale = -1f;

        private void OnHaptic(HapticRequest r)
        {
            hapticCount++;
            if (r.Hand == Hand.Left)
            {
                leftHaptics++;
            }
            else
            {
                rightHaptics++;
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (fixedDt > 0f)
            {
                Time.fixedDeltaTime = fixedDt;
            }
            if (timeScale >= 0f)
            {
                Time.timeScale = timeScale;
            }
            if (haptics != null)
            {
                haptics.Raised -= OnHaptic;
            }
            if (anchor != null)
            {
                anchor.Clear(owner);
            }
            if (scene.IsValid() && scene.isLoaded)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Object.DestroyImmediate(root);
                }
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator NormalStrokes_EntryFeedbackWithin2Frames_RealFixedUpdates()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " is missing: run the scene builder.");
            anchor = UnityEditor.AssetDatabase.LoadAssetAtPath<RippleAnchor>(RippleAnchorPath);
            haptics = UnityEditor.AssetDatabase.LoadAssetAtPath<HapticRequestEventChannel>(HapticChannelPath);
#else
            Assert.Ignore("Needs the Editor (loads the prefab through the AssetDatabase).");
            GameObject prefab = null;
#endif
            Assert.IsNotNull(anchor, "RippleAnchor missing: run the scene builder");
            Assert.IsNotNull(haptics);
            var field = new RippleField(64);
            anchor.Set(field, owner);
            haptics.Raised += OnHaptic;
            fixedDt = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 72f; // 08-architecture.md starting point
            // An unfocused Editor renders few frames: run several fixed steps per frame. Latency is still counted in
            // rendered frames (stricter: more steps fit in one frame, none may slip to a third frame).
            timeScale = Time.timeScale;
            Time.timeScale = 4f;

            scene = SceneManager.CreateScene("FeedbackLatency", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            var rig = RowingScenarioRig.Create(instance, scene.GetPhysicsScene(), 0f);
            OarFeedback fb = rig.Right.GetComponent<OarFeedback>();
            Assert.IsNotNull(fb, "The right oar has no OarFeedback: run the scene builder");
            Assert.IsTrue(fb.isActiveAndEnabled, "the shipped component runs on its own FixedUpdate");
            AudioSource oneShots = fb.transform.Find("OarOneShots").GetComponent<AudioSource>();

#if UNITY_EDITOR
            var feedback = new UnityEditor.SerializedObject(fb);
            var plunks = feedback.FindProperty("plunks");
            Assert.Greater(plunks.arraySize, 0);
            for (int i = 0; i < plunks.arraySize; i++)
            {
                var clip = (AudioClip)plunks.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.AreEqual(AudioDataLoadState.Loaded, clip.loadState, clip.name);
            }
            var drip = (AudioClip)feedback.FindProperty("drip").objectReferenceValue;
            Assert.AreEqual(AudioDataLoadState.Loaded, drip.loadState, drip.name);
            Assert.IsFalse(oneShots.isPlaying);
#endif

            // The rig steps the physics inside the real fixed loop; OarFeedback reacts in its own FixedUpdate.
            rig.Begin(RowingStroke.Normal());
            bool wasIn = false;
            int crossFrame = -1;
            int entries = 0;
            int worst = 0;
            bool soundPlayed = false;
            for (int step = 0; step < 72 * 9; step++)
            {
                yield return new WaitForFixedUpdate();
                rig.Step(Time.fixedDeltaTime);
                bool nowIn = rig.Right.InWater;
                if (nowIn && !wasIn)
                {
                    crossFrame = Time.frameCount;
                    entries++;
                }
                wasIn = nowIn;
                if (crossFrame >= 0 && fb.LastEntryHapticFrame >= crossFrame && fb.LastEntryRippleFrame >= crossFrame &&
                    fb.LastEntrySoundFrame >= crossFrame)
                {
                    int late = Mathf.Max(fb.LastEntryHapticFrame, Mathf.Max(fb.LastEntryRippleFrame, fb.LastEntrySoundFrame)) - crossFrame;
                    worst = Mathf.Max(worst, late);
                    soundPlayed |= oneShots.isPlaying;
                    crossFrame = -1;
                }
                else if (crossFrame >= 0 && Time.frameCount - crossFrame > 2)
                {
                    worst = Mathf.Max(worst, Time.frameCount - crossFrame);
                    crossFrame = -1;
                }
            }
            Debug.Log($"SCENARIO feedback.entries value={entries} count band=>= 4 {(entries >= 4 ? "PASS" : "FAIL")}\n" +
                      $"SCENARIO feedback.latency_frames value={worst} frames band=<= 2 {(worst <= 2 ? "PASS" : "FAIL")}");
            Assert.GreaterOrEqual(entries, 4, "9 s of normal strokes at 30/min");
            Assert.LessOrEqual(worst, 2, "haptic, ripple and plunk start <= 2 frames after the blade crosses (28 ms)");
            Assert.Greater(hapticCount, 0);
            // Feedback matrix: the haptic of a blade goes to the hand of that oar; both oars row here.
            Assert.Greater(leftHaptics, 0, "left oar → left hand");
            Assert.Greater(rightHaptics, 0, "right oar → right hand");
            Assert.Greater(field.SpawnCount, 0);
            if (AudioSettings.GetConfiguration().dspBufferSize > 0 && AudioSettings.outputSampleRate > 0)
            {
                Assert.IsTrue(soundPlayed, "the plunk clip is playing on the one-shot source");
            }
        }
    }
}
