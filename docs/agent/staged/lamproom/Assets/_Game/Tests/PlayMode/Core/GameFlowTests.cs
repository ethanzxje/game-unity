using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Core.Tests
{
    // 08-architecture.md: only GameFlow changes scenes, always behind the ScreenFader (07-comfort.md).
    // Lamp room (decision 2026-12-12): own scene, entered through a fade, return to the previous content scene.
    public sealed class GameFlowTests
    {
        private const string RowingPool = "RowingPool";

        private GameObject faderGo;
        private GameObject flowGo;
        private ScreenFader fader;
        private GameFlow flow;
        private StringEventChannel loadRequested;
        private StringEventChannel sceneLoaded;
        private VoidEventChannel returnRequested;
        private string lastLoaded;
        private float maxAlphaSeen = -1f;
        private float minAlphaAtSceneChange = 2f;

        private static void Set(object target, string field, object value)
        {
            FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "missing field " + field);
            f.SetValue(target, value);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            loadRequested = ScriptableObject.CreateInstance<StringEventChannel>();
            sceneLoaded = ScriptableObject.CreateInstance<StringEventChannel>();
            returnRequested = ScriptableObject.CreateInstance<VoidEventChannel>();
            sceneLoaded.Raised += OnSceneLoadedChannel;

            faderGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fader = faderGo.AddComponent<ScreenFader>();

            flowGo = new GameObject("GameFlow");
            flowGo.SetActive(false);
            flow = flowGo.AddComponent<GameFlow>();
            Set(flow, "fader", fader);
            Set(flow, "loadSceneRequested", loadRequested);
            Set(flow, "sceneLoaded", sceneLoaded);
            Set(flow, "returnSceneRequested", returnRequested);
            flowGo.SetActive(true);

            SceneManager.sceneLoaded += OnUnitySceneLoaded;
            SceneManager.sceneUnloaded += OnUnitySceneUnloaded;
            // Start fades in (no first scene).
            yield return new WaitUntil(() => fader.Alpha <= 0f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.sceneLoaded -= OnUnitySceneLoaded;
            SceneManager.sceneUnloaded -= OnUnitySceneUnloaded;
            yield return WaitIdle();
            string current = flow.CurrentScene;
            Object.Destroy(flowGo);
            Object.Destroy(faderGo);
            if (current.Length > 0 && SceneManager.GetSceneByName(current).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(current);
            }
            Object.Destroy(loadRequested);
            Object.Destroy(sceneLoaded);
            Object.Destroy(returnRequested);
        }

        private void OnSceneLoadedChannel(string scene)
        {
            lastLoaded = scene;
        }

        private void OnUnitySceneLoaded(Scene s, LoadSceneMode mode)
        {
            minAlphaAtSceneChange = Mathf.Min(minAlphaAtSceneChange, fader.Alpha);
        }

        private void OnUnitySceneUnloaded(Scene s)
        {
            minAlphaAtSceneChange = Mathf.Min(minAlphaAtSceneChange, fader.Alpha);
        }

        private IEnumerator WaitIdle()
        {
            float t0 = Time.realtimeSinceStartup;
            while (flow != null && flow.IsBusy)
            {
                maxAlphaSeen = Mathf.Max(maxAlphaSeen, fader.Alpha);
                Assert.Less(Time.realtimeSinceStartup - t0, 30f, "scene change did not finish");
                yield return null;
            }
        }

        private static void RequireInBuildList(params string[] scenes)
        {
            foreach (string s in scenes)
            {
                if (!Application.CanStreamedLevelBeLoaded(s))
                {
                    Assert.Ignore($"scene '{s}' is not in the build list: run SceneBuilder.BuildAll first.");
                }
            }
        }

        [UnityTest]
        public IEnumerator Load_SceneNotInBuildList_StaysAndClearsView()
        {
            LogAssert.Expect(LogType.Error, new Regex("not in the build list"));
            flow.Load("NoSuchScene_LampRoomTest");
            Assert.IsTrue(flow.IsBusy);
            yield return WaitIdle();
            Assert.Greater(maxAlphaSeen, 0.5f, "went (almost) black first");
            Assert.AreEqual(0f, fader.Alpha, 1e-6f, "view restored, player not left in black");
            Assert.AreEqual("", flow.CurrentScene);
            Assert.AreEqual("", flow.PreviousScene, "a failed load is not remembered");
            Assert.IsNull(lastLoaded);
        }

        [UnityTest]
        public IEnumerator ReturnToPrevious_WithoutPrevious_WarnsAndDoesNothing()
        {
            LogAssert.Expect(LogType.Warning, new Regex("no previous scene"));
            returnRequested.Raise();
            Assert.IsFalse(flow.IsBusy);
            yield return null;
            Assert.AreEqual(0f, fader.Alpha, 1e-6f, "no fade for an ignored request");
        }

        [UnityTest]
        public IEnumerator EnterLampRoom_LoadsBehindFade_RegistersSpawn()
        {
            RequireInBuildList(GameFlow.LampRoomScene);
            flow.EnterLampRoom();
            yield return WaitIdle();
            Assert.AreEqual(GameFlow.LampRoomScene, flow.CurrentScene);
            Assert.AreEqual(GameFlow.LampRoomScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameFlow.LampRoomScene, lastLoaded, "sceneLoaded raised after the fade-in");
            Assert.AreEqual(1f, minAlphaAtSceneChange, 1e-6f, "scene loaded only while the view was black");
            Assert.AreEqual(0f, fader.Alpha, 1e-6f);

            PlayerSpawnPoint spawn = Object.FindAnyObjectByType<PlayerSpawnPoint>();
            Assert.IsNotNull(spawn, "the lamp room has a PlayerSpawnPoint (on Spawn_Point)");
            Assert.IsNotNull(spawn.Anchor, "spawn point wired to the anchor asset");
            Assert.AreSame(spawn, spawn.Anchor.Spawn, "spawn registered for the rig");
        }

        [UnityTest]
        public IEnumerator EnterLampRoomFromContentScene_ThenReturn_RestoresPreviousBehindFade()
        {
            RequireInBuildList(RowingPool, GameFlow.LampRoomScene);
            loadRequested.Raise(RowingPool);
            yield return WaitIdle();
            Assert.AreEqual(RowingPool, flow.CurrentScene);

            minAlphaAtSceneChange = 2f;
            flow.EnterLampRoom();
            yield return WaitIdle();
            Assert.AreEqual(GameFlow.LampRoomScene, flow.CurrentScene);
            Assert.AreEqual(RowingPool, flow.PreviousScene);
            Assert.IsFalse(SceneManager.GetSceneByName(RowingPool).isLoaded, "one content scene at a time");
            PlayerSpawnAnchor anchor = Object.FindAnyObjectByType<PlayerSpawnPoint>().Anchor;

            returnRequested.Raise();
            yield return WaitIdle();
            Assert.AreEqual(RowingPool, flow.CurrentScene);
            Assert.AreEqual("", flow.PreviousScene, "the return is not remembered");
            Assert.AreEqual(RowingPool, lastLoaded);
            Assert.IsFalse(SceneManager.GetSceneByName(GameFlow.LampRoomScene).isLoaded);
            Assert.IsNull(anchor.Spawn, "lamp room spawn cleared on unload");
            Assert.AreEqual(1f, minAlphaAtSceneChange, 1e-6f, "every load/unload happened while black");
            Assert.AreEqual(0f, fader.Alpha, 1e-6f);
        }

        [UnityTest]
        public IEnumerator RequestWhileBusy_IsIgnoredWithWarning()
        {
            // Logged in this order: the ignored request at once, the missing scene after the fade-out.
            LogAssert.Expect(LogType.Warning, new Regex("while a scene change is running"));
            LogAssert.Expect(LogType.Error, new Regex("not in the build list"));
            flow.Load("NoSuchScene_LampRoomTest");
            flow.EnterLampRoom();
            yield return WaitIdle();
            Assert.AreEqual("", flow.CurrentScene);
        }
    }
}
