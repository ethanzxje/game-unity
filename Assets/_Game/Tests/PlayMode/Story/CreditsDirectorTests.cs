using System.Collections;
using System.Reflection;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// Goal 2026-12-13 B4 (16-scene-script.md scene 10): on the title the credits run ≤ 15 s — the team page, then the
    /// sound page at 6 s — then CreditsFinished once (GameFlow fades back to the start screen); pause stops them.
    /// </summary>
    public sealed class CreditsDirectorTests
    {
        private GameObject go;
        private GameObject team;
        private GameObject sound;
        private IntEventChannel state;
        private VoidEventChannel finished;
        private BoolEventChannel pause;

        [SetUp]
        public void SetUp()
        {
            state = ScriptableObject.CreateInstance<IntEventChannel>();
            finished = ScriptableObject.CreateInstance<VoidEventChannel>();
            pause = ScriptableObject.CreateInstance<BoolEventChannel>();
            team = new GameObject("Team");
            sound = new GameObject("Sound");
            go = new GameObject("Credits");
            go.SetActive(false);
            CreditsDirector d = go.AddComponent<CreditsDirector>();
            Set(d, "chapterStateChanged", state);
            Set(d, "creditsFinished", finished);
            Set(d, "pauseChanged", pause);
            Set(d, "teamPage", team);
            Set(d, "soundPage", sound);
            go.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(team);
            Object.DestroyImmediate(sound);
            Object.DestroyImmediate(state);
            Object.DestroyImmediate(finished);
            Object.DestroyImmediate(pause);
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, field);
            f.SetValue(target, value);
        }

        // Bug 2026-12-16 (Chapter1ScenarioTests: credits 11.99 s < CreditsSeconds): when the title state is raised before
        // the director's Update in the same frame (another script's Update), that frame's deltaTime passed before the
        // credits began and must not count.
        [UnityTest]
        public IEnumerator Title_TheEnteringFramesDeltaIsNotCounted()
        {
            CreditsDirector d = go.GetComponent<CreditsDirector>();
            Time.captureDeltaTime = 0.5f; // a long scene-change frame
            yield return null;
            state.Raise((int)ChapterState.Title);
            typeof(CreditsDirector).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(d, null);
            Assert.IsTrue(d.IsRunning);
            Assert.AreEqual(0f, d.PlayTime, 1e-4f, "no time before the title");
            Assert.IsTrue(team.activeSelf, "the team page still shows on the first frame");
            yield return null;
            Assert.AreEqual(0.5f, d.PlayTime, 1e-3f, "the next frame counts");
        }

        [UnityTest]
        public IEnumerator Title_TeamThenSound_FinishedOnceWithinFifteenSeconds()
        {
            CreditsDirector d = go.GetComponent<CreditsDirector>();
            int count = 0;
            float finishedAt = -1f;
            finished.Raised += () =>
            {
                count++;
                finishedAt = d.PlayTime;
            };
            Assert.IsFalse(team.activeSelf, "pages hidden before the title");
            Assert.IsFalse(sound.activeSelf);
            yield return null;
            Assert.IsFalse(d.IsRunning, "not before the title");
            Time.captureDeltaTime = 0.05f;
            state.Raise((int)ChapterState.Title);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Assert.IsTrue(team.activeSelf, "team page first");
            Assert.IsFalse(sound.activeSelf);
            int frames = 0;
            while (d.PlayTime < 6.5f && frames++ < 400)
            {
                yield return null;
            }
            Assert.IsFalse(team.activeSelf);
            Assert.IsTrue(sound.activeSelf, "sound credits from 6 s");
            pause.Raise(true);
            float held = d.PlayTime;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            Assert.AreEqual(held, d.PlayTime, 1e-4f, "paused credits hold");
            pause.Raise(false);
            int guard = 0;
            while (!d.IsFinished && guard++ < 400)
            {
                yield return null;
            }
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Assert.AreEqual(1, count, "CreditsFinished once");
            Assert.LessOrEqual(finishedAt, 15f, "credits at most 15 s");
            Assert.GreaterOrEqual(finishedAt, ChapterTimelines.CreditsSeconds - 0.05f);
        }
    }
}
