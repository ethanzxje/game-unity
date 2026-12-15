using System.Collections;
using System.Reflection;
using MyVrGame.Core.Events;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Video;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// The 360° memory (15-video-360.md "Playback in the game"; the intro is the real-time cut scene since the user
    /// decision 2026-12-14): a missing file falls back to the still at once, the timeline lasts as long as the
    /// narration needs (never cut), and MemoryFinished is raised once.
    /// </summary>
    public sealed class Video360PlayerTests
    {
        private GameObject go;
        private VoidEventChannel finished;
        private Texture2D still;
        private AudioClip narration;

        [SetUp]
        public void SetUp()
        {
            finished = ScriptableObject.CreateInstance<VoidEventChannel>();
            still = new Texture2D(4, 2);
            // 20 s of silence: longer than the 15 s minimum, so the timeline must stretch to 0.5 + 20 + 0.5 + 1 = 22 s.
            narration = AudioClip.Create("Narration", 20 * 8000, 1, 8000, false);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(finished);
            Object.DestroyImmediate(still);
            Object.DestroyImmediate(narration);
        }

        private Video360Player Make(string file)
        {
            go = new GameObject("Video360Test");
            go.SetActive(false);
            Video360Player player = go.AddComponent<Video360Player>();
            Set(player, "kind", Video360Kind.Memory);
            Set(player, "videoFile", file);
            Set(player, "stills", new Texture[] { still });
            Set(player, "finished", finished);
            Set(player, "lines", new[] { narration });
            VideoPlayer vp = go.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            Set(player, "video", vp);
            go.SetActive(true);
            return player;
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, field);
            f.SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator MissingFile_StillAtOnce_TimelineCoversNarration_FinishedOnce()
        {
            int count = 0;
            finished.Raised += () => count++;
            Video360Player player = Make("no_such_file.mp4");
            Time.captureDeltaTime = 0.05f;
            yield return null;
            Assert.IsTrue(player.UsingStills, "missing file → the still at once");
            Assert.AreEqual(ChapterTimelines.MemoryLength(narration.length), player.Length, 1e-3f);
            Assert.GreaterOrEqual(player.Length, narration.length + 1f, "the narration is never cut off");
            int guard = 0;
            while (!player.IsFinished && guard++ < 1000)
            {
                yield return null;
            }
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Assert.IsTrue(player.IsFinished);
            Assert.AreEqual(1, count, "MemoryFinished once");
        }
    }
}
