using MyVrGame.Core.Settings;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    public sealed class WaterLeavesTests
    {
        private static CurrentLaneSettings Lane() => new CurrentLaneSettings
        {
            enabled = true, laneZ = 10f, coreHalfWidth = 3f, rampWidth = 6f, speed = 0.6f, xMin = -50f, xMax = 50f,
        };

        private static WaterLeaves Make(out GameObject go)
        {
            go = new GameObject("leaves");
            var l = go.AddComponent<WaterLeaves>();
            l.Configure(Lane(), 0f, 32, 32);
            return l;
        }

        [Test]
        public void Count_IsCappedAtForty()
        {
            var l = Make(out GameObject go);
            l.Configure(Lane(), 0f, 500, 500);
            Assert.LessOrEqual(l.ActiveCount, 40);
            Assert.LessOrEqual(l.ActiveFlecks, 40);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Leaves_DriftAtTheCurrentSpeed()
        {
            var l = Make(out GameObject go);
            Vector2 p0 = l.PositionOf(0);
            float expected = Lane().Create().VelocityAt(p0.x, p0.y).x * 2f;
            l.Step(2f);
            Assert.AreEqual(p0.x + expected, l.PositionOf(0).x, 1e-4f);
            Assert.AreEqual(p0.y, l.PositionOf(0).y, 1e-5f);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Flecks_DriftAtTheCurrentSpeed()
        {
            var l = Make(out GameObject go);
            Vector2 p0 = l.FleckPositionOf(3);
            float expected = Lane().Create().VelocityAt(p0.x, p0.y).x * 2f;
            l.Step(2f);
            Assert.AreEqual(p0.x + expected, l.FleckPositionOf(3).x, 1e-4f);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Markers_DenseEnoughToShowEightInA40mWindow()
        {
            var l = Make(out GameObject go);
            l.Configure(Lane(), 0f, 40, 40);
            int inWindow = 0;
            for (int i = 0; i < 40; i++)
            {
                if (Mathf.Abs(l.PositionOf(i).x) < 20f) { inWindow++; }
                if (Mathf.Abs(l.FleckPositionOf(i).x) < 20f) { inWindow++; }
            }
            Assert.GreaterOrEqual(inWindow, 8);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void LowTier_ShowsNoLeaves()
        {
            var l = Make(out GameObject go);
            l.ApplyTier(QualityTier.Low);
            Assert.AreEqual(0, l.ActiveCount);
            Assert.AreEqual(32, l.ActiveFlecks, "foam flecks stay on every tier");
            l.ApplyTier(QualityTier.Medium);
            Assert.AreEqual(32, l.ActiveCount);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Leaves_StayInsideTheLaneWhileStepping()
        {
            var l = Make(out GameObject go);
            for (int k = 0; k < 2000; k++)
            {
                l.Step(0.5f);
            }
            for (int i = 0; i < l.ActiveCount; i++)
            {
                Vector2 p = l.PositionOf(i);
                Assert.LessOrEqual(Mathf.Abs(p.y - 10f), 3.01f);
                Assert.LessOrEqual(p.x, 50f);
            }
            Object.DestroyImmediate(go);
        }
    }
}
