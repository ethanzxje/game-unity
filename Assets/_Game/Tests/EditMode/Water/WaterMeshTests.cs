using System.Collections.Generic;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water": camera-centred radial mesh, vertex spacing 0.15 m within 10 m, coarser beyond,
    // flat far rings; <= 40 k triangles (09-performance.md: water mesh <= 40 k).
    public sealed class WaterMeshTests
    {
        private Mesh mesh;

        [TearDown]
        public void TearDown()
        {
            if (mesh != null)
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void Create_DefaultSettings_HasAtMostFortyThousandTriangles()
        {
            mesh = WaterMeshGenerator.Create(WaterMeshSettings.Default, false);
            int tris = mesh.triangles.Length / 3;
            Debug.Log($"[WaterMesh] {tris} triangles, {mesh.vertexCount} vertices");
            Assert.LessOrEqual(tris, 40000);
            Assert.Greater(tris, 20000, "the fine zone alone needs ~29 k triangles");
        }

        [Test]
        public void ComputeRings_Within10Meters_SpacingIsAtMost15Centimeters()
        {
            WaterMeshSettings s = WaterMeshSettings.Default;
            var radii = new List<float>();
            var counts = new List<int>();
            WaterMeshGenerator.ComputeRings(s, radii, counts);
            float prev = 0f;
            for (int i = 0; i < radii.Count; i++)
            {
                if (radii[i] <= 10f)
                {
                    Assert.LessOrEqual(radii[i] - prev, 0.15f + 1e-4f, $"radial gap at ring {i}");
                    float arc = 2f * Mathf.PI * radii[i] / counts[i];
                    Assert.LessOrEqual(arc, 0.15f + 1e-4f, $"arc spacing at ring {i} (r = {radii[i]})");
                }
                prev = radii[i];
            }
        }

        [Test]
        public void ComputeRings_Beyond10Meters_IsCoarserAndReachesTheOuterRadius()
        {
            WaterMeshSettings s = WaterMeshSettings.Default;
            var radii = new List<float>();
            var counts = new List<int>();
            WaterMeshGenerator.ComputeRings(s, radii, counts);
            Assert.GreaterOrEqual(radii[radii.Count - 1], s.outerRadius);
            Assert.Greater(s.SpacingAt(30f), s.SpacingAt(12f));
            Assert.Greater(s.SpacingAt(12f), 0.15f);
            Assert.GreaterOrEqual(radii[radii.Count - 1], 50f * Mathf.Sqrt(2f), "covers the lagoon corners");
        }

        [Test]
        public void OuterRadius_PassesEveryFogEnd_AndStaysInsideTheFarClip()
        {
            // Regression 2026-12-12 (open sea): with an 80 m rim and no bank the lighthouse 110 m away floated above a
            // band of water. Fog ends ≤ 400 m (04-art-direction.md "Mood per time of day"); far clip 600 m (RigBuilder).
            WaterMeshSettings s = WaterMeshSettings.Default;
            Assert.Greater(s.outerRadius, 400f, "rim must be fully fogged into the horizon colour");
            Assert.Less(s.outerRadius, 600f, "rim must not be cut by the far clip plane");
        }

        [Test]
        public void SpacingAtWaveFade_IsBelowHalfTheShortestWavelength_NoAliasing()
        {
            // The shader fades every wave term out between the applier's fade distances (DefaultFadeStart -> DefaultFadeEnd). Where the fade
            // weight is still >= 5 % the vertex spacing must resolve the shortest wave (0.7 m) with >= 2 samples.
            WaterMeshSettings s = WaterMeshSettings.Default;
            float lambdaMin = 0.7f;
            for (float r = 0f; r <= WaterSurfaceApplier.DefaultFadeEnd; r += 0.05f)
            {
                float t = Mathf.Clamp01((r - WaterSurfaceApplier.DefaultFadeStart) / (WaterSurfaceApplier.DefaultFadeEnd - WaterSurfaceApplier.DefaultFadeStart));
                float fade = 1f - t * t * (3f - 2f * t);
                if (fade >= 0.05f)
                {
                    Assert.LessOrEqual(s.SpacingAt(r), lambdaMin * 0.5f, $"spacing at r = {r} m (fade {fade:F2})");
                }
            }
        }

        [Test]
        public void Create_Bounds_CoverTheOuterRadiusAndWaveHeight()
        {
            mesh = WaterMeshGenerator.Create(WaterMeshSettings.Default, false);
            Assert.GreaterOrEqual(mesh.bounds.extents.x, 80f);
            Assert.GreaterOrEqual(mesh.bounds.extents.z, 80f);
            Assert.GreaterOrEqual(mesh.bounds.extents.y, 0.1f);
        }

        [Test]
        public void Create_AllTriangles_FaceUpAndIndicesAreValid()
        {
            mesh = WaterMeshGenerator.Create(WaterMeshSettings.Default, false);
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Assert.Less(t[i], v.Length);
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Assert.Greater(n.y, 0f, $"triangle {i / 3} faces down or is degenerate");
            }
        }

        [Test]
        public void Create_EveryEdgeIsSharedByTwoTrianglesExceptTheOuterBoundary_NoCracks()
        {
            mesh = WaterMeshGenerator.Create(WaterMeshSettings.Default, false);
            int[] t = mesh.triangles;
            var edges = new Dictionary<long, int>();
            for (int i = 0; i < t.Length; i += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    int a = t[i + k];
                    int b = t[i + (k + 1) % 3];
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    edges.TryGetValue(key, out int c);
                    edges[key] = c + 1;
                }
            }
            int open = 0;
            foreach (KeyValuePair<long, int> e in edges)
            {
                Assert.LessOrEqual(e.Value, 2, "an edge belongs to more than two triangles");
                if (e.Value == 1)
                {
                    open++;
                }
            }
            var radii = new List<float>();
            var counts = new List<int>();
            WaterMeshGenerator.ComputeRings(WaterMeshSettings.Default, radii, counts);
            Assert.AreEqual(counts[counts.Count - 1], open, "only the outer ring edge is open (no T-junction cracks)");
        }
    }
}
