using System;
using System.Collections;
using System.Reflection;
using MyVrGame.Core.Events;
using MyVrGame.Core.Settings;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyVrGame.UI.Tests
{
    /// <summary>
    /// Goal 2026-12-13 B7 (06-ui-ux.md "Subtitles"): world-anchored at 1.5 m in front of and 15° below the head when
    /// the line starts, held there; off with Settings → Subtitles; 0 bytes allocated per frame.
    /// </summary>
    public sealed class FatherSubtitlesTests
    {
        private GameObject go;
        private GameObject panel;
        private GameObject head;
        private GameObject rig;
        private SubtitleEventChannel channel;
        private GameSettingsAnchor anchor;
        private FatherSubtitles subs;

        [SetUp]
        public void SetUp()
        {
            channel = ScriptableObject.CreateInstance<SubtitleEventChannel>();
            anchor = ScriptableObject.CreateInstance<GameSettingsAnchor>();
            anchor.Set(GameSettings.CreateDefault());
            rig = new GameObject("Rig");
            head = new GameObject("Head");
            head.transform.SetParent(rig.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            panel = new GameObject("Panel");
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(panel.transform, false);
            TextMeshPro text = textGo.AddComponent<TextMeshPro>();
            go = new GameObject("Subtitles");
            go.SetActive(false);
            subs = go.AddComponent<FatherSubtitles>();
            Set("subtitleRequested", channel);
            Set("settings", anchor);
            Set("head", head.transform);
            Set("rigRoot", rig.transform);
            Set("panel", panel);
            Set("text", text);
            go.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(panel);
            Object.DestroyImmediate(rig);
            Object.DestroyImmediate(channel);
            Object.DestroyImmediate(anchor);
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(FatherSubtitles).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, field);
            f.SetValue(subs, value);
        }

        [UnityTest]
        public IEnumerator Line_ShownAtOnePointFiveMetresBelowView_HeldWhenHeadTurns()
        {
            yield return null;
            Assert.IsFalse(subs.Showing);
            channel.Raise(new Subtitle("Welcome home.", 2f));
            Assert.IsTrue(subs.Showing);
            Assert.AreEqual("Welcome home.", subs.Text);
            Vector3 eye = head.transform.position;
            Vector3 at = panel.transform.position;
            Vector3 flat = at - eye;
            flat.y = 0f;
            Assert.AreEqual(1.5f, flat.magnitude, 0.02f, "1.5 m in front of the eye (horizontal, as PanelPlacement)");
            float below = Vector3.Angle(Vector3.forward, (at - eye).normalized);
            Assert.AreEqual(15f, below, 1f, "15° below the view");
            Assert.Less(at.y, eye.y);
            head.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return null;
            Assert.AreEqual(at, panel.transform.position, "world-anchored: does not follow the head");
        }

        [Test]
        public void SubtitlesOff_LineNotShown()
        {
            anchor.Current.subtitles = false;
            anchor.Raise();
            channel.Raise(new Subtitle("Welcome home.", 2f));
            Assert.IsFalse(subs.Showing);
        }

        [UnityTest]
        public IEnumerator Update_WhileShowing_ZeroBytesPerFrame()
        {
            channel.Raise(new Subtitle("A long line for the allocation check.", 30f));
            yield return null;
            var update = (Action)Delegate.CreateDelegate(typeof(Action), subs, "Update");
            update(); // warm-up (JIT)
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                update();
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.IsTrue(subs.Showing);
            Assert.AreEqual(0L, allocated, "FatherSubtitles.Update allocated over 300 frames (09-performance.md: 0 B per frame)");
        }
    }
}
