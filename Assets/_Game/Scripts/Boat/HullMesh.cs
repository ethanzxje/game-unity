using System;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Closed low-poly hull proxy for <see cref="HullForces"/> (11-open-questions.md: ≤ 200 triangles): welded
    /// vertices, triangle indices with outward winding (Unity clockwise) and per-triangle outward normals, all in the
    /// body's local frame. Plain data, built once at load.
    /// </summary>
    public sealed class HullMesh
    {
        /// <summary>Points per cross-section of the canoe (port gunwale → keel → starboard gunwale).</summary>
        public const int CanoeSectionPoints = 9;

        public readonly Vector3[] Vertices;
        public readonly int[] Triangles;
        public readonly Vector3[] Normals;

        /// <summary>Build from welded vertices and triangle indices (outward = Unity front face).</summary>
        public HullMesh(Vector3[] vertices, int[] triangles)
        {
            if (vertices == null || triangles == null || triangles.Length % 3 != 0)
            {
                throw new ArgumentException("HullMesh needs vertices and a triangle list.");
            }
            Vertices = vertices;
            Triangles = triangles;
            Normals = new Vector3[triangles.Length / 3];
            for (int i = 0; i < Normals.Length; i++)
            {
                Vector3 a = vertices[triangles[i * 3]];
                Vector3 b = vertices[triangles[i * 3 + 1]];
                Vector3 c = vertices[triangles[i * 3 + 2]];
                Normals[i] = Vector3.Cross(b - a, c - a).normalized;
            }
        }

        public int TriangleCount => Normals.Length;

        /// <summary>Enclosed volume, m³ (signed-tetrahedron sum; positive for outward winding).</summary>
        public float Volume()
        {
            double v = 0d;
            for (int i = 0; i < Triangles.Length; i += 3)
            {
                Vector3 a = Vertices[Triangles[i]];
                Vector3 b = Vertices[Triangles[i + 1]];
                Vector3 c = Vertices[Triangles[i + 2]];
                v += Vector3.Dot(a, Vector3.Cross(b, c)) / 6d;
            }
            return (float)v;
        }

        /// <summary>
        /// From render-mesh arrays: welds vertices closer than <paramref name="weldDistance"/> (imported meshes split
        /// vertices per normal; fewer vertices = fewer water samples per step).
        /// </summary>
        public static HullMesh FromArrays(Vector3[] vertices, int[] triangles, float weldDistance = 1e-4f)
        {
            var map = new int[vertices.Length];
            var welded = new Vector3[vertices.Length];
            int count = 0;
            float d2 = weldDistance * weldDistance;
            for (int i = 0; i < vertices.Length; i++)
            {
                int found = -1;
                for (int j = 0; j < count; j++)
                {
                    if ((welded[j] - vertices[i]).sqrMagnitude <= d2)
                    {
                        found = j;
                        break;
                    }
                }
                if (found < 0)
                {
                    welded[count] = vertices[i];
                    found = count++;
                }
                map[i] = found;
            }
            var outVertices = new Vector3[count];
            Array.Copy(welded, outVertices, count);
            var outTriangles = new int[triangles.Length];
            int t = 0;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = map[triangles[i]];
                int b = map[triangles[i + 1]];
                int c = map[triangles[i + 2]];
                if (a == b || b == c || a == c)
                {
                    continue;
                }
                outTriangles[t++] = a;
                outTriangles[t++] = b;
                outTriangles[t++] = c;
            }
            Array.Resize(ref outTriangles, t);
            return new HullMesh(outVertices, outTriangles);
        }

        /// <summary>Axis-aligned closed box centred on the origin (tests, floating crates): 12 triangles.</summary>
        public static HullMesh Box(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var v = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                v[i] = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            }
            int[] t =
            {
                0, 2, 3, 0, 3, 1, // z-
                4, 5, 7, 4, 7, 6, // z+
                0, 4, 6, 0, 6, 2, // x-
                1, 3, 7, 1, 7, 5, // x+
                0, 1, 5, 0, 5, 4, // y-
                2, 6, 7, 2, 7, 3, // y+
            };
            return new HullMesh(v, t);
        }

        /// <summary>
        /// Canoe-like hull, closed by a deck so the submerged volume is exact: shallow-V bottom up to a chine just
        /// under the waterline, near-vertical sides (wide waterplane = roll stiffness), pointed ends, keel rocker.
        /// </summary>
        public static HullMesh Canoe(CanoeShape s)
        {
            CanoeArrays(s, out Vector3[] vertices, out int[] triangles);
            return new HullMesh(vertices, triangles);
        }

        /// <summary>
        /// Lid over the open top of <see cref="Canoe"/>: the gunwale line of each station, port and starboard, joined by
        /// upward-facing triangles ((stations − 1) × 2). The water mask under the boat's visual uses it: it writes depth
        /// at the gunwale so the water surface, which runs on through the hull, is not drawn inside the boat.
        /// </summary>
        public static void CanoeDeckArrays(CanoeShape s, out Vector3[] vertices, out int[] triangles)
        {
            CanoeArrays(s, out Vector3[] hull, out _);
            const int m = CanoeSectionPoints;
            int stations = hull.Length / m;
            vertices = new Vector3[stations * 2];
            for (int i = 0; i < stations; i++)
            {
                vertices[i * 2] = hull[i * m];             // port gunwale
                vertices[i * 2 + 1] = hull[i * m + m - 1]; // starboard gunwale
            }
            triangles = new int[(stations - 1) * 6];
            int t = 0;
            for (int i = 0; i < stations - 1; i++)
            {
                int p0 = i * 2, s0 = i * 2 + 1, p1 = (i + 1) * 2, s1 = (i + 1) * 2 + 1;
                triangles[t++] = p0; triangles[t++] = s1; triangles[t++] = s0;
                triangles[t++] = p0; triangles[t++] = p1; triangles[t++] = s1;
            }
        }

        /// <summary>Vertex and triangle arrays of <see cref="Canoe"/> (the builder makes the mesh asset from them).</summary>
        public static void CanoeArrays(CanoeShape s, out Vector3[] vertices, out int[] triangles)
        {
            int stations = Mathf.Max(3, s.Stations);
            const int m = CanoeSectionPoints;
            vertices = new Vector3[stations * m];
            // Half section, keel → gunwale: lateral fraction of the half beam, height fraction keel → chine.
            float[] fx = { 0f, 0.55f, 0.93f, 0.985f, 1f };
            float[] fy = { 0f, 0.30f, 1f };
            for (int i = 0; i < stations; i++)
            {
                float z = -s.Length * 0.5f + s.Length * i / (stations - 1);
                float u = Mathf.Abs(2f * z / s.Length);
                float b = s.Beam * 0.5f * Mathf.Max(0f, 1f - u * u);
                float yKeel = -s.KeelDepth * (1f - 0.5f * u * u * u);
                float yChine = yKeel + s.ChineHeight * (1f - 0.3f * u * u);
                float yGunwale = s.GunwaleHeight + 0.06f * u * u;
                for (int j = 0; j < 5; j++)
                {
                    float y = j <= 2 ? yKeel + (yChine - yKeel) * fy[j] : (j == 3 ? (yChine + yGunwale) * 0.5f : yGunwale);
                    float x = b * fx[j];
                    vertices[i * m + 4 + j] = new Vector3(x, y, z);
                    vertices[i * m + 4 - j] = new Vector3(-x, y, z);
                }
            }
            triangles = new int[(stations - 1) * (m - 1 + 1) * 6];
            int t = 0;
            for (int i = 0; i < stations - 1; i++)
            {
                for (int k = 0; k < m - 1; k++)
                {
                    int a = i * m + k, b = i * m + k + 1, c = (i + 1) * m + k + 1, d = (i + 1) * m + k;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = d;
                }
                // Deck between the gunwales.
                int p0 = i * m, s0 = i * m + m - 1, s1 = (i + 1) * m + m - 1, p1 = (i + 1) * m;
                triangles[t++] = p0; triangles[t++] = s1; triangles[t++] = s0;
                triangles[t++] = p0; triangles[t++] = p1; triangles[t++] = s1;
            }
        }
    }
}
