using System;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Cuts a boat's render mesh into cross-sections and joins them into the closed low-poly hull proxy of
    /// <see cref="HullForces"/> (02-gameplay.md "Rowing" rule 4: buoyancy and drag come from the hull the player
    /// sees). The mesh is in the boat's axes: +X starboard, +Y up, +Z bow, symmetric about X = 0. Plain C#, run by
    /// the boat builder (not per frame); every query is a line against all triangles.
    /// Section, port → starboard (<see cref="SectionPoints"/> points): gunwale, mid side, chine, keel top, keel
    /// bottom, then the same mirrored. A hull without a keel gives coincident points that the weld of
    /// <see cref="HullMesh.FromArrays"/> removes.
    /// </summary>
    public static class HullSections
    {
        /// <summary>Points per cross-section.</summary>
        public const int SectionPoints = 10;

        /// <summary>The keel is sampled this far off the centre plane, m: mesh seams lie exactly on X = 0.</summary>
        private const float CentreOffset = 0.004f;

        /// <summary>Step of the search for the gunwale from the top of the mesh down, m.</summary>
        private const float GunwaleStep = 0.01f;

        /// <summary>
        /// Smallest outer half-beam that counts as the gunwale, m. Anything narrower above the sheer is a thin
        /// centre-line feature (stem post, mast step, flag staff), not the hull side. Kept under the stem itself:
        /// the bow sections of a pointed hull are only 0.05 m wide per side at the sheer.
        /// </summary>
        public const float MinGunwaleHalfBeam = 0.03f;

        /// <summary>
        /// Outer half-beam at height <paramref name="y"/> on station <paramref name="z"/>: the largest |x| where the
        /// line along X through (y, z) crosses a triangle. 0 when it crosses none.
        /// </summary>
        public static float HalfBeam(Vector3[] vertices, int[] triangles, float y, float z)
        {
            float best = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (Cross(vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]], 1, 2, y, z, 0, out float x))
                {
                    best = Mathf.Max(best, Mathf.Abs(x));
                }
            }
            return best;
        }

        /// <summary>Lowest point of the mesh on the vertical line through (x, z). False when the line misses it.</summary>
        public static bool Lowest(Vector3[] vertices, int[] triangles, float x, float z, out float y)
        {
            return Vertical(vertices, triangles, x, z, false, out y);
        }

        /// <summary>Highest point of the mesh on the vertical line through (x, z). False when the line misses it.</summary>
        public static bool Highest(Vector3[] vertices, int[] triangles, float x, float z, out float y)
        {
            return Vertical(vertices, triangles, x, z, true, out y);
        }

        /// <summary>
        /// The closed proxy of the hull in <paramref name="vertices"/> / <paramref name="triangles"/>: one section
        /// per entry of <paramref name="stations"/> (0 = stern end … 1 = bow end, ascending), the ends pulled in by
        /// <paramref name="sternInset"/> / <paramref name="bowInset"/> m (a raked transom or stem has no full section
        /// at the very end). Outward winding as <see cref="HullMesh"/> wants it; (stations − 1) × 20 + 16 triangles
        /// before welding.
        /// </summary>
        public static void Proxy(Vector3[] vertices, int[] triangles, float[] stations, float sternInset, float bowInset,
            out Vector3[] proxyVertices, out int[] proxyTriangles)
        {
            if (vertices == null || triangles == null || stations == null || stations.Length < 2 || vertices.Length == 0)
            {
                throw new ArgumentException("HullSections.Proxy needs a mesh and at least two stations.");
            }
            float maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < vertices.Length; i++)
            {
                maxY = Mathf.Max(maxY, vertices[i].y);
                minZ = Mathf.Min(minZ, vertices[i].z);
                maxZ = Mathf.Max(maxZ, vertices[i].z);
            }
            float z0 = minZ + sternInset;
            float z1 = maxZ - bowInset;
            const int m = SectionPoints;
            int count = stations.Length;
            proxyVertices = new Vector3[count * m];
            for (int i = 0; i < count; i++)
            {
                float z = z0 + (z1 - z0) * stations[i];
                if (!Lowest(vertices, triangles, CentreOffset, z, out float yKeel))
                {
                    throw new ArgumentException($"HullSections.Proxy: no hull on the centre line at z = {z:F3} m.");
                }
                float keelHalf = Mathf.Max(HalfBeam(vertices, triangles, yKeel + 0.004f, z), 0.01f);
                if (!Lowest(vertices, triangles, keelHalf + 0.03f, z, out float yBottom) || yBottom < yKeel)
                {
                    yBottom = yKeel;
                }
                float yGunwale = yBottom + 0.02f;
                for (float y = maxY - 0.005f; y > yBottom + 0.02f; y -= GunwaleStep)
                {
                    if (HalfBeam(vertices, triangles, y, z) > MinGunwaleHalfBeam)
                    {
                        yGunwale = y;
                        break;
                    }
                }
                float yMid = 0.5f * (yBottom + yGunwale);
                float chine = Mathf.Max(HalfBeam(vertices, triangles, yBottom + 0.01f, z), keelHalf);
                float mid = Mathf.Max(HalfBeam(vertices, triangles, yMid, z), keelHalf);
                float gunwale = Mathf.Max(HalfBeam(vertices, triangles, yGunwale - 0.005f, z), keelHalf);

                int o = i * m;
                SetPair(proxyVertices, o, 0, gunwale, yGunwale, z);
                SetPair(proxyVertices, o, 1, mid, yMid, z);
                SetPair(proxyVertices, o, 2, chine, yBottom, z);
                SetPair(proxyVertices, o, 3, keelHalf, yBottom, z);
                SetPair(proxyVertices, o, 4, keelHalf, yKeel, z);
            }

            proxyTriangles = new int[(count - 1) * m * 6 + 2 * (m - 2) * 3];
            int t = 0;
            for (int i = 0; i < count - 1; i++)
            {
                for (int k = 0; k < m - 1; k++)
                {
                    int a = i * m + k, b = i * m + k + 1, c = (i + 1) * m + k + 1, d = (i + 1) * m + k;
                    proxyTriangles[t++] = a; proxyTriangles[t++] = b; proxyTriangles[t++] = c;
                    proxyTriangles[t++] = a; proxyTriangles[t++] = c; proxyTriangles[t++] = d;
                }
                // Deck between the gunwales (closes the volume).
                int p0 = i * m, s0 = i * m + m - 1, s1 = (i + 1) * m + m - 1, p1 = (i + 1) * m;
                proxyTriangles[t++] = p0; proxyTriangles[t++] = s1; proxyTriangles[t++] = s0;
                proxyTriangles[t++] = p0; proxyTriangles[t++] = p1; proxyTriangles[t++] = s1;
            }
            t = Cap(proxyTriangles, t, 0, true);
            Cap(proxyTriangles, t, (count - 1) * m, false);
        }

        /// <summary>Point <paramref name="k"/> of the half section on both sides: port at k, starboard at 9 − k.</summary>
        private static void SetPair(Vector3[] target, int offset, int k, float halfBeam, float y, float z)
        {
            target[offset + k] = new Vector3(-halfBeam, y, z);
            target[offset + SectionPoints - 1 - k] = new Vector3(halfBeam, y, z);
        }

        /// <summary>
        /// End cap of one section: the keel strip (3, 4, 5, 6) as two triangles and a fan from point 3 over the part
        /// above the bottom line, which is convex (a fan from a gunwale would fold over the keel notch).
        /// </summary>
        private static int Cap(int[] triangles, int t, int offset, bool stern)
        {
            t = CapTriangle(triangles, t, offset, 3, 4, 5, stern);
            t = CapTriangle(triangles, t, offset, 3, 5, 6, stern);
            t = CapTriangle(triangles, t, offset, 3, 6, 7, stern);
            t = CapTriangle(triangles, t, offset, 3, 7, 8, stern);
            t = CapTriangle(triangles, t, offset, 3, 8, 9, stern);
            t = CapTriangle(triangles, t, offset, 3, 9, 0, stern);
            t = CapTriangle(triangles, t, offset, 3, 0, 1, stern);
            t = CapTriangle(triangles, t, offset, 3, 1, 2, stern);
            return t;
        }

        private static int CapTriangle(int[] triangles, int t, int offset, int a, int b, int c, bool flip)
        {
            triangles[t++] = offset + a;
            triangles[t++] = offset + (flip ? c : b);
            triangles[t++] = offset + (flip ? b : c);
            return t;
        }

        private static bool Vertical(Vector3[] vertices, int[] triangles, float x, float z, bool highest, out float y)
        {
            bool any = false;
            y = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (!Cross(vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]], 0, 2, x, z, 1, out float hit))
                {
                    continue;
                }
                if (!any || (highest ? hit > y : hit < y))
                {
                    y = hit;
                }
                any = true;
            }
            return any;
        }

        /// <summary>
        /// Where the line {axis <paramref name="u"/> = <paramref name="u0"/>, axis <paramref name="v"/> =
        /// <paramref name="v0"/>} crosses the triangle: its coordinate on axis <paramref name="w"/>. Barycentric test
        /// in the (u, v) projection; triangles seen edge-on are skipped.
        /// </summary>
        private static bool Cross(Vector3 a, Vector3 b, Vector3 c, int u, int v, float u0, float v0, int w, out float value)
        {
            value = 0f;
            float au = a[u], av = a[v], bu = b[u], bv = b[v], cu = c[u], cv = c[v];
            if ((au > u0 && bu > u0 && cu > u0) || (au < u0 && bu < u0 && cu < u0)
                || (av > v0 && bv > v0 && cv > v0) || (av < v0 && bv < v0 && cv < v0))
            {
                return false;
            }
            float d = (bv - cv) * (au - cu) + (cu - bu) * (av - cv);
            if (Mathf.Abs(d) < 1e-12f)
            {
                return false;
            }
            float l1 = ((bv - cv) * (u0 - cu) + (cu - bu) * (v0 - cv)) / d;
            float l2 = ((cv - av) * (u0 - cu) + (au - cu) * (v0 - cv)) / d;
            float l3 = 1f - l1 - l2;
            const float tolerance = -1e-5f;
            if (l1 < tolerance || l2 < tolerance || l3 < tolerance)
            {
                return false;
            }
            value = l1 * a[w] + l2 * b[w] + l3 * c[w];
            return true;
        }
    }
}
