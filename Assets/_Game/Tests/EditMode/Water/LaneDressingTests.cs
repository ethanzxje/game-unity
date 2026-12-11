using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water: Currents" (upright cues, decision log 2026-12-11): reed clumps on both lane edges,
    // 0.8-1.5 m tall, every 3-5 m, leaning 10-25 deg with the current speed; a float rope anchored on the lane edges and
    // bowed downstream >= 1 m over 10 m; V3 sees the cues at 10-25 m. RowingPool lane: z = 10, core +-3 m, 6 m ramps,
    // 0.6 m/s, x in [-50, 50].
    public sealed class LaneDressingTests
    {
        private static CurrentLaneSettings Lane() => new CurrentLaneSettings
        {
            enabled = true, laneZ = 10f, coreHalfWidth = 3f, rampWidth = 6f, speed = 0.6f, xMin = -50f, xMax = 50f,
        };

        [Test]
        public void ReedLean_StaysInTenToTwentyFiveDegrees_AndGrowsWithSpeed()
        {
            float prev = 0f;
            for (float s = 0.05f; s <= 0.8f; s += 0.05f)
            {
                float lean = LaneDressing.ReedLeanDegrees(s);
                Assert.GreaterOrEqual(lean, 10f);
                Assert.LessOrEqual(lean, 25f);
                Assert.Greater(lean, prev, "lean grows with the current speed");
                prev = lean;
            }
            Assert.AreEqual(25f, LaneDressing.ReedLeanDegrees(2f), 1e-4f, "clamped above the comfort limit");
            Assert.AreEqual(0f, LaneDressing.ReedLeanDegrees(0f), 1e-4f, "still water: upright");
        }

        [Test]
        public void ReedEdges_AreInsideTheRamp_WhereTheWaterMoves()
        {
            CurrentLaneSettings lane = Lane();
            CurrentField field = lane.Create();
            float off = LaneDressing.EdgeOffset(lane);
            Assert.Greater(off, lane.coreHalfWidth);
            Assert.Less(off, lane.coreHalfWidth + lane.rampWidth);
            float lean = LaneDressing.ReedLeanDegrees(field.VelocityAt(0f, lane.laneZ + off).x);
            Assert.GreaterOrEqual(lean, 10f);
        }

        [Test]
        public void Clumps_LineBothEdges_EveryThreeToFiveMetres()
        {
            CurrentLaneSettings lane = Lane();
            var buf = new Vector2[LaneDressing.MaxClumps];
            int n = LaneDressing.ClumpPositions(lane, 7, buf);
            Assert.Greater(n, 30);
            float off = LaneDressing.EdgeOffset(lane);
            foreach (float side in new[] { -1f, 1f })
            {
                float lastX = float.NaN;
                int count = 0;
                for (int i = 0; i < n; i++)
                {
                    if (Mathf.Sign(buf[i].y - lane.laneZ) != side)
                    {
                        continue;
                    }
                    Assert.AreEqual(lane.laneZ + side * off, buf[i].y, 0.51f, "on the edge line (+-0.5 m jitter)");
                    Assert.Greater(buf[i].x, lane.xMin);
                    Assert.Less(buf[i].x, lane.xMax);
                    if (!float.IsNaN(lastX))
                    {
                        float gap = buf[i].x - lastX;
                        Assert.GreaterOrEqual(gap, 3f - 1e-4f);
                        Assert.LessOrEqual(gap, 5f + 1e-4f);
                    }
                    lastX = buf[i].x;
                    count++;
                }
                Assert.Greater(count, 15, "side " + side);
            }
        }

        [Test]
        public void ReedHeights_AreZeroPointEightToOnePointFiveMetres()
        {
            for (int i = 0; i < 200; i++)
            {
                float h = LaneDressing.ReedHeight(i, 7);
                Assert.GreaterOrEqual(h, 0.8f);
                Assert.LessOrEqual(h, 1.5f);
            }
        }

        [Test]
        public void Rope_IsAnchoredOnTheEdges_AndBowsDownstreamAtLeastOneMetrePerTenMetres()
        {
            CurrentLaneSettings lane = Lane();
            CurrentField field = lane.Create();
            float zA = lane.laneZ - lane.coreHalfWidth - lane.rampWidth;
            float zB = lane.laneZ + lane.coreHalfWidth + lane.rampWidth;
            Assert.AreEqual(0f, LaneDressing.RopeBow(field, lane, 0f, zA), 1e-4f, "anchor in still water");
            Assert.AreEqual(0f, LaneDressing.RopeBow(field, lane, 0f, zB), 1e-4f, "anchor in still water");
            float max = 0f;
            for (float z = zA; z <= zB; z += 0.25f)
            {
                float b = LaneDressing.RopeBow(field, lane, 0f, z);
                Assert.GreaterOrEqual(b, 0f, "never upstream");
                max = Mathf.Max(max, b);
            }
            Assert.GreaterOrEqual(max / (zB - zA) * 10f, 1f, "bow >= 1 m over 10 m");
        }

        [Test]
        public void ViewV3_SeesTheEdgesBetweenTenAndTwentyFiveMetres()
        {
            // V3 stands 10 m before the ramp edge on the lane axis line x = 0 (RowingPoolBuilder).
            CurrentLaneSettings lane = Lane();
            float v3z = lane.laneZ - lane.coreHalfWidth - lane.rampWidth - 10f;
            float off = LaneDressing.EdgeOffset(lane);
            float near = lane.laneZ - off - v3z;
            float far = lane.laneZ + off - v3z;
            Assert.GreaterOrEqual(near, 10f);
            Assert.LessOrEqual(far, 25f);
        }

        [Test]
        public void BuiltDressing_IsOneSmallMesh_WithTheLaneShader()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Data/Water/LaneDressing.asset");
            Assert.IsNotNull(mesh, "run the scene builder");
            Assert.LessOrEqual(mesh.GetIndexCount(0) / 3, 12000, "one draw, <= 12 k triangles");
            Assert.Greater(mesh.GetIndexCount(0) / 3, 1000);
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_LaneDressing.mat");
            Assert.IsNotNull(mat);
            Assert.AreEqual("MyVrGame/LaneDressing", mat.shader.name);
            Assert.IsTrue(mat.shader.isSupported);
            Vector4 sway = mat.GetVector("_Sway");
            Assert.AreEqual(Mathf.Round(sway.y * WaterTime.WrapSeconds), sway.y * WaterTime.WrapSeconds, 1e-3f,
                "sway frequency loops at the water time wrap");
        }
    }
}
