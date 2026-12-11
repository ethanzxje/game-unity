using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // Placeholder karst towers for the world reflection (decision log 2026-12-12): <= 15 k triangles in total, 40-300 m
    // from the lagoon centre, outside the 100 m rowing area (+3 m bank) and therefore outside the current lane.
    public sealed class KarstTowerMeshTests
    {
        private const float LagoonHalf = 50f + 3f; // RowingPoolLayout.HalfSize + WaterSurfaceBuilder.BankWidth

        [Test]
        public void Generate_HasTheDeclaredCounts()
        {
            KarstTowerMesh.Generate(KarstTowerMesh.RowingPoolTowers[0], out Vector3[] v, out Vector3[] n, out Vector2[] uv, out int[] t);
            Assert.AreEqual(KarstTowerMesh.VertexCount, v.Length);
            Assert.AreEqual(v.Length, n.Length);
            Assert.AreEqual(v.Length, uv.Length);
            Assert.AreEqual(KarstTowerMesh.TriangleCount * 3, t.Length);
            foreach (int i in t)
            {
                Assert.That(i, Is.InRange(0, v.Length - 1));
            }
        }

        [Test]
        public void AllTowers_StayUnderTheTriangleBudget()
        {
            Assert.LessOrEqual(KarstTowerMesh.TriangleCount * KarstTowerMesh.RowingPoolTowers.Length, 15000);
        }

        [Test]
        public void Generate_BoundsMatchTheSpec()
        {
            foreach (KarstTowerSpec s in KarstTowerMesh.RowingPoolTowers)
            {
                KarstTowerMesh.Generate(s, out Vector3[] v, out _, out _, out _);
                float minY = float.MaxValue, maxY = float.MinValue, maxR = 0f;
                foreach (Vector3 p in v)
                {
                    minY = Mathf.Min(minY, p.y);
                    maxY = Mathf.Max(maxY, p.y);
                    maxR = Mathf.Max(maxR, new Vector2(p.x, p.z).magnitude);
                }
                Assert.AreEqual(-KarstTowerMesh.BaseDepth, minY, 1e-3f, "base below the water");
                Assert.That(maxY, Is.InRange(s.height, s.height * 1.1f), "top");
                Assert.LessOrEqual(maxR, s.baseRadius * KarstTowerMesh.MaxRadiusFactor + 0.2f * s.baseRadius, "radius");
                Assert.Greater(maxR, s.baseRadius * 0.6f);
            }
        }

        [Test]
        public void Generate_NormalsPointOutward()
        {
            KarstTowerMesh.Generate(KarstTowerMesh.RowingPoolTowers[1], out Vector3[] v, out Vector3[] n, out _, out _);
            int cols = KarstTowerMesh.Segments + 1;
            for (int r = 0; r < KarstTowerMesh.Rings; r++)
            {
                Vector3 centre = Vector3.zero;
                for (int s = 0; s < KarstTowerMesh.Segments; s++)
                {
                    centre += v[r * cols + s];
                }
                centre /= KarstTowerMesh.Segments;
                for (int s = 0; s < cols; s++)
                {
                    int i = r * cols + s;
                    Vector3 radial = v[i] - centre;
                    radial.y = 0f;
                    Assert.Greater(Vector3.Dot(n[i], radial), 0f, "ring " + r + " vertex " + s);
                }
            }
            Assert.Greater(n[v.Length - 1].y, 0.9f, "cap points up");
        }

        [Test]
        public void Towers_StandOutsideTheRowingAreaWithin40To300m()
        {
            foreach (KarstTowerSpec s in KarstTowerMesh.RowingPoolTowers)
            {
                float reach = s.baseRadius * (KarstTowerMesh.MaxRadiusFactor + 0.2f);
                float d = s.position.magnitude;
                Assert.That(d - reach, Is.GreaterThanOrEqualTo(40f), "near edge >= 40 m from the centre");
                Assert.That(d + reach, Is.LessThanOrEqualTo(300f), "far edge <= 300 m");
                bool outside = Mathf.Abs(s.position.x) - reach > LagoonHalf || Mathf.Abs(s.position.y) - reach > LagoonHalf;
                Assert.IsTrue(outside, "tower at " + s.position + " overlaps the lagoon / bank");
            }
        }
    }
}
