using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.UI.Tests
{
    // Requirements: docs/game/06-ui-ux.md "Placement and size (menu)" and "Ray".
    public class PanelMathTests
    {
        [Test]
        public void Hit_RayFromFront_ReturnsDistance()
        {
            bool hit = PanelRayMath.Hit(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 1.4f), Vector3.forward, 10f, out float d);
            Assert.IsTrue(hit);
            Assert.AreEqual(1.4f, d, 1e-5f);
        }

        [Test]
        public void Hit_RayFromBehind_Misses()
        {
            Assert.IsFalse(PanelRayMath.Hit(new Vector3(0f, 0f, 2f), Vector3.back, new Vector3(0f, 0f, 1.4f), Vector3.forward, 10f, out _));
        }

        [Test]
        public void Hit_ParallelOrAway_Misses()
        {
            Assert.IsFalse(PanelRayMath.Hit(Vector3.zero, Vector3.right, new Vector3(0f, 0f, 1.4f), Vector3.forward, 10f, out _));
            Assert.IsFalse(PanelRayMath.Hit(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 1.4f), Vector3.forward, 1f, out _));
        }

        [Test]
        public void HitIndex_LastMatchingActiveRectWins()
        {
            var rects = new[] { new Rect(-10, -10, 20, 20), new Rect(-5, -5, 10, 10), new Rect(100, 100, 5, 5) };
            var active = new[] { true, true, true };
            Assert.AreEqual(1, PanelRayMath.HitIndex(Vector2.zero, rects, active, 3));
            active[1] = false;
            Assert.AreEqual(0, PanelRayMath.HitIndex(Vector2.zero, rects, active, 3));
            Assert.AreEqual(-1, PanelRayMath.HitIndex(new Vector2(50, 50), rects, active, 3));
        }

        [Test]
        public void SliderValue_ClampsToTrack()
        {
            Assert.AreEqual(0.5f, PanelRayMath.SliderValue(0f, -100f, 100f), 1e-5f);
            Assert.AreEqual(0f, PanelRayMath.SliderValue(-300f, -100f, 100f), 1e-5f);
            Assert.AreEqual(1f, PanelRayMath.SliderValue(300f, -100f, 100f), 1e-5f);
        }

        [Test]
        public void Place_UsesHeadYawOnly_LevelHorizon()
        {
            Quaternion head = Quaternion.Euler(-30f, 90f, 20f); // looking up, turned right, tilted
            PanelPlacement.Place(new Vector3(0f, 1f, 0f), head, 1.4f, 8f, out Vector3 pos, out Quaternion rot);
            Assert.AreEqual(1.4f, pos.x, 1e-4f);
            Assert.AreEqual(0f, pos.z, 1e-4f);
            Assert.AreEqual(1f - 1.4f * Mathf.Tan(8f * Mathf.Deg2Rad), pos.y, 1e-4f);
            Assert.AreEqual(0f, (rot * Vector3.right).y, 1e-4f, "no roll: the panel's horizontal edge stays level");
            Assert.Greater(Vector3.Dot(rot * Vector3.forward, pos - new Vector3(0f, 1f, 0f)), 0f, "forward points away from the eye");
        }

        [Test]
        public void Place_LookingStraightDown_StillInFront()
        {
            Quaternion head = Quaternion.Euler(90f, 0f, 0f);
            PanelPlacement.Place(Vector3.zero, head, 1.4f, 8f, out Vector3 pos, out _);
            Assert.AreEqual(1.4f, pos.z, 1e-4f);
        }

        [Test]
        public void AroundHead_ZeroYaw_IsStraightAheadAndBelow()
        {
            Vector3 p = PanelPlacement.AroundHead(Vector3.zero, 0f, 1.3f, 12f);
            Assert.AreEqual(0f, p.x, 1e-5f);
            Assert.AreEqual(1.3f, p.z, 1e-5f);
            Assert.Less(p.y, 0f);
        }

        [Test]
        public void TriggerEdge_UsesHysteresis()
        {
            var t = new TriggerEdge();
            t.Update(0.5f);
            Assert.IsFalse(t.Held);
            t.Update(0.6f);
            Assert.IsTrue(t.Pressed);
            t.Update(0.4f);
            Assert.IsTrue(t.Held, "0.4 is above the release threshold 0.35");
            Assert.IsFalse(t.Pressed);
            t.Update(0.3f);
            Assert.IsTrue(t.Released);
            Assert.IsFalse(t.Held);
        }
    }
}
