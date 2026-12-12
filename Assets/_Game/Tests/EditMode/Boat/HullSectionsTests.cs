using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    /// <summary>
    /// <see cref="HullSections"/>: the hull proxy is cut from the boat the player sees (02-gameplay.md "Rowing" build
    /// rule 4), so the cut must give a closed, outward mesh of the hull's own size within the 200-triangle budget.
    /// </summary>
    public sealed class HullSectionsTests
    {
        private static readonly float[] Stations = { 0f, 0.25f, 0.5f, 0.75f, 1f };

        /// <summary>A box hull 1.4 × 0.6 × 3.4 m (bottom at y = 0) with a keel 0.06 × 0.03 m under it, as triangle soup.</summary>
        private static void KeeledBox(out Vector3[] vertices, out int[] triangles)
        {
            HullMesh hull = HullMesh.Box(new Vector3(1.4f, 0.6f, 3.4f));
            HullMesh keel = HullMesh.Box(new Vector3(0.06f, 0.03f, 3.4f));
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (Vector3 p in hull.Vertices) { v.Add(p + new Vector3(0f, 0.3f, 0f)); }
            t.AddRange(hull.Triangles);
            foreach (Vector3 p in keel.Vertices) { v.Add(p + new Vector3(0f, -0.015f, 0f)); }
            foreach (int i in keel.Triangles) { t.Add(i + hull.Vertices.Length); }
            vertices = v.ToArray();
            triangles = t.ToArray();
        }

        private static bool IsClosed(HullMesh mesh)
        {
            var edges = new Dictionary<long, int>();
            int[] t = mesh.Triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    long key = ((long)t[i + k] << 32) | (uint)t[i + (k + 1) % 3];
                    edges.TryGetValue(key, out int n);
                    edges[key] = n + 1;
                }
            }
            foreach (KeyValuePair<long, int> edge in edges)
            {
                long reverse = ((edge.Key & 0xFFFFFFFFL) << 32) | (edge.Key >> 32);
                if (edge.Value != 1 || !edges.TryGetValue(reverse, out int back) || back != 1)
                {
                    return false;
                }
            }
            return true;
        }

        [Test]
        public void HalfBeam_LineThroughABox_IsTheHalfWidth()
        {
            HullMesh box = HullMesh.Box(new Vector3(2f, 1f, 4f));

            Assert.AreEqual(1f, HullSections.HalfBeam(box.Vertices, box.Triangles, 0.1f, 0.3f), 1e-4f);
            Assert.AreEqual(0f, HullSections.HalfBeam(box.Vertices, box.Triangles, 0.7f, 0.3f), 1e-6f, "above the box");
            Assert.AreEqual(0f, HullSections.HalfBeam(box.Vertices, box.Triangles, 0.1f, 2.5f), 1e-6f, "ahead of the box");
        }

        [Test]
        public void LowestAndHighest_VerticalLineThroughABox_AreBottomAndTop()
        {
            HullMesh box = HullMesh.Box(new Vector3(2f, 1f, 4f));

            Assert.IsTrue(HullSections.Lowest(box.Vertices, box.Triangles, 0.3f, -1.1f, out float low));
            Assert.IsTrue(HullSections.Highest(box.Vertices, box.Triangles, 0.3f, -1.1f, out float high));
            Assert.AreEqual(-0.5f, low, 1e-4f);
            Assert.AreEqual(0.5f, high, 1e-4f);
            Assert.IsFalse(HullSections.Lowest(box.Vertices, box.Triangles, 1.5f, 0f, out _), "beside the box");
        }

        [Test]
        public void Proxy_BoxHull_IsClosedOutwardAndHasTheBoxVolume()
        {
            HullMesh box = HullMesh.Box(new Vector3(1.4f, 0.6f, 3.4f));

            HullSections.Proxy(box.Vertices, box.Triangles, Stations, 0.01f, 0.01f, out Vector3[] vertices, out int[] triangles);
            HullMesh proxy = HullMesh.FromArrays(vertices, triangles);

            Assert.IsTrue(IsClosed(proxy), "every edge shared by two triangles running opposite ways");
            Assert.LessOrEqual(proxy.TriangleCount, 200, "proxy budget (11-open-questions.md)");
            // 1.4 m wide, 3.38 m between the end sections; the gunwale is found within one 0.01 m search step of the top.
            Assert.AreEqual(1.4f * 0.6f * 3.38f, proxy.Volume(), 0.06f);
        }

        [Test]
        public void Proxy_HullWithKeel_KeepsTheKeelAsTheLowestPoint()
        {
            KeeledBox(out Vector3[] hull, out int[] hullTriangles);

            HullSections.Proxy(hull, hullTriangles, Stations, 0.01f, 0.01f, out Vector3[] vertices, out int[] triangles);
            HullMesh proxy = HullMesh.FromArrays(vertices, triangles);

            float lowest = float.MaxValue, widestAtKeel = 0f;
            foreach (Vector3 v in proxy.Vertices)
            {
                lowest = Mathf.Min(lowest, v.y);
                if (v.y < -0.02f)
                {
                    widestAtKeel = Mathf.Max(widestAtKeel, Mathf.Abs(v.x));
                }
            }
            Assert.IsTrue(IsClosed(proxy));
            Assert.AreEqual(-0.03f, lowest, 1e-3f, "keel bottom");
            Assert.AreEqual(0.03f, widestAtKeel, 1e-3f, "the keel is a narrow strip, not a V across the bottom");
            Assert.AreEqual(1.4f * 0.6f * 3.38f + 0.06f * 0.03f * 3.38f, proxy.Volume(), 0.06f);
        }

        [Test]
        public void Proxy_ThinPostAboveTheSheer_IsNotTakenForTheGunwale()
        {
            // Box hull 1.4 × 0.6 × 3.4 m (top at y = 0.6) with a 2 cm post standing 0.3 m above it on the centre
            // line, exactly on the middle station (stem post, flag staff).
            HullMesh hull = HullMesh.Box(new Vector3(1.4f, 0.6f, 3.4f));
            HullMesh post = HullMesh.Box(new Vector3(0.02f, 0.3f, 0.02f));
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (Vector3 p in hull.Vertices) { v.Add(p + new Vector3(0f, 0.3f, 0f)); }
            t.AddRange(hull.Triangles);
            foreach (Vector3 p in post.Vertices) { v.Add(p + new Vector3(0f, 0.75f, 0f)); }
            foreach (int i in post.Triangles) { t.Add(i + hull.Vertices.Length); }
            Vector3[] soup = v.ToArray();
            int[] soupTriangles = t.ToArray();
            Assert.AreEqual(0.01f, HullSections.HalfBeam(soup, soupTriangles, 0.8f, 0f), 1e-4f, "the post is on the middle station");
            Assert.Less(0.01f, HullSections.MinGunwaleHalfBeam);

            HullSections.Proxy(soup, soupTriangles, Stations, 0.01f, 0.01f, out Vector3[] vertices, out int[] triangles);
            HullMesh proxy = HullMesh.FromArrays(vertices, triangles);

            float highest = float.MinValue, widestAtTop = 0f;
            foreach (Vector3 p in proxy.Vertices)
            {
                highest = Mathf.Max(highest, p.y);
            }
            foreach (Vector3 p in proxy.Vertices)
            {
                if (Mathf.Abs(p.z) < 0.01f && p.y > highest - 1e-3f)
                {
                    widestAtTop = Mathf.Max(widestAtTop, Mathf.Abs(p.x));
                }
            }
            Assert.IsTrue(IsClosed(proxy));
            Assert.LessOrEqual(highest, 0.6f + 1e-4f, "the gunwale is the top of the box, not the top of the post");
            Assert.GreaterOrEqual(highest, 0.6f - 0.011f, "found within one search step of the sheer");
            Assert.AreEqual(0.7f, widestAtTop, 1e-3f, "full beam at the gunwale of the station under the post");
            Assert.AreEqual(1.4f * 0.6f * 3.38f, proxy.Volume(), 0.06f);
        }

        [Test]
        public void Proxy_FewerThanTwoStations_Throws()
        {
            HullMesh box = HullMesh.Box(Vector3.one);

            Assert.Throws<System.ArgumentException>(() =>
                HullSections.Proxy(box.Vertices, box.Triangles, new[] { 0.5f }, 0f, 0f, out _, out _));
        }
    }
}
