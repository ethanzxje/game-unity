using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.Water
{
    /// <summary>
    /// Builds the radial water mesh: a centre vertex and concentric rings whose spacing follows
    /// <see cref="WaterMeshSettings.SpacingAt"/>. Rings with different vertex counts are joined by a zipper (no
    /// T-junctions, so the vertex displacement leaves no cracks). Positions only (y = 0): the shader derives
    /// everything from the world position. Run once at start (or by the capture tool); not per frame.
    /// </summary>
    public static class WaterMeshGenerator
    {
        /// <summary>Radius and vertex count of every ring (ring 0 is the first ring around the centre vertex).</summary>
        public static void ComputeRings(in WaterMeshSettings s, List<float> radii, List<int> counts)
        {
            radii.Clear();
            counts.Clear();
            float r = 0f;
            while (r < s.outerRadius)
            {
                r = Mathf.Min(r + s.SpacingAt(r), s.outerRadius);
                float spacing = s.SpacingAt(r);
                radii.Add(r);
                counts.Add(Mathf.Max(s.minSegments, Mathf.CeilToInt(2f * Mathf.PI * r / spacing)));
            }
        }

        /// <summary>Triangle count of the mesh described by the rings (centre fan + zipper between rings).</summary>
        public static int CountTriangles(List<int> counts)
        {
            int tris = counts.Count > 0 ? counts[0] : 0;
            for (int i = 0; i + 1 < counts.Count; i++)
            {
                tris += counts[i] + counts[i + 1];
            }
            return tris;
        }

        public static Mesh Create(in WaterMeshSettings s, bool markNoLongerReadable)
        {
            var radii = new List<float>();
            var counts = new List<int>();
            ComputeRings(s, radii, counts);

            int vertexCount = 1;
            var ringStart = new int[radii.Count];
            for (int i = 0; i < radii.Count; i++)
            {
                ringStart[i] = vertexCount;
                vertexCount += counts[i];
            }
            var vertices = new Vector3[vertexCount];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < radii.Count; i++)
            {
                for (int j = 0; j < counts[i]; j++)
                {
                    float a = 2f * Mathf.PI * j / counts[i];
                    vertices[ringStart[i] + j] = new Vector3(Mathf.Cos(a) * radii[i], 0f, Mathf.Sin(a) * radii[i]);
                }
            }

            var indices = new List<int>(CountTriangles(counts) * 3);
            for (int j = 0; j < counts[0]; j++)
            {
                AddUp(indices, vertices, 0, ringStart[0] + j, ringStart[0] + (j + 1) % counts[0]);
            }
            for (int i = 0; i + 1 < radii.Count; i++)
            {
                Zipper(indices, vertices, ringStart[i], counts[i], ringStart[i + 1], counts[i + 1]);
            }

            var mesh = new Mesh { name = "WaterRadial" };
            mesh.indexFormat = vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            // Vertices move in the shader; the surface stays within a few cm of y = 0.
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2f * s.outerRadius, 4f, 2f * s.outerRadius));
            if (markNoLongerReadable)
            {
                mesh.UploadMeshData(true);
            }
            return mesh;
        }

        private static void Zipper(List<int> idx, Vector3[] v, int aStart, int na, int bStart, int nb)
        {
            int i = 0;
            int j = 0;
            while (i < na || j < nb)
            {
                bool advanceA = j >= nb || (i < na && (long)(i + 1) * nb <= (long)(j + 1) * na);
                int a0 = aStart + i % na;
                int b0 = bStart + j % nb;
                if (advanceA)
                {
                    AddUp(idx, v, a0, aStart + (i + 1) % na, b0);
                    i++;
                }
                else
                {
                    AddUp(idx, v, a0, bStart + (j + 1) % nb, b0);
                    j++;
                }
            }
        }

        /// <summary>Add the triangle so its front face looks up (+Y).</summary>
        private static void AddUp(List<int> idx, Vector3[] v, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (n.y >= 0f)
            {
                idx.Add(a);
                idx.Add(b);
                idx.Add(c);
            }
            else
            {
                idx.Add(a);
                idx.Add(c);
                idx.Add(b);
            }
        }
    }
}
