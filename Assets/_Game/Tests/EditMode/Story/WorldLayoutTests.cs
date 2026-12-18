using MyVrGame.EditorTools.Builders;
using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// World look pass 2026-12-15, step 4 (04-art-direction.md "World scale (VR)"): the rowing route of Sea1 stays clear
    /// 5 m on each side (only the reef, the hazard the player steers round, sits beside it), and the lamp room's table
    /// and stand tops never overlap (5 cm apart at least).
    /// </summary>
    public class WorldLayoutTests
    {
        private const float RouteClearance = 5f;

        [Test]
        public void Sea1_RouteClearFiveMetresEachSide_TheReefBesideIt()
        {
            Scene scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Vector2 a = Flat(Sea1Builder.Start);
                Vector2 b = Flat(Sea1Builder.JettyTip);
                foreach (string name in new[] { "SeaRocks_A", "SeaRocks_B", "SeaRocks_C", "HomeHouse",
                    "Strata_SeaRocks_A", "Strata_SeaRocks_B", "Strata_SeaRocks_C" })
                {
                    float d = NearestToRoute(scene, name, a, b);
                    Assert.GreaterOrEqual(d, RouteClearance, $"{name}: {d:F1} m from the route");
                }
                Assert.That(NearestToRoute(scene, "Strata_Reef", a, b), Is.InRange(1.5f, 8f), "reef ledges");
                float reef = NearestToRoute(scene, "Reef", a, b);
                Assert.That(reef, Is.InRange(1.5f, 8f), "the reef sits beside the route: in view, not on it");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LampRoom_TableAndStandTops_AtLeastFiveCentimetresApart()
        {
            var tops = new (string name, Vector3 centre, Vector2 half)[]
            {
                ("RepairTable", LampRoomLayout.RepairTable, LampRoomLayout.RepairTableSize * 0.5f),
                ("LensTable", LampRoomLayout.LensTable, LampRoomLayout.RepairTableSize * 0.5f),
                ("MirrorStand", LampRoomLayout.MirrorStand, new Vector2(0.16f, 0.16f)),
                ("KeepsakeStand", LampRoomLayout.Keepsake, new Vector2(0.16f, 0.16f)),
            };
            for (int i = 0; i < tops.Length; i++)
            {
                for (int j = i + 1; j < tops.Length; j++)
                {
                    float gap = RectGap(tops[i].centre, tops[i].half, tops[j].centre, tops[j].half);
                    Assert.GreaterOrEqual(gap, 0.05f, $"{tops[i].name} / {tops[j].name}: {gap:F3} m apart");
                }
            }
        }

        // 04-art-direction.md "World scale (VR)": nothing within 0.5 m of a viewpoint's eye (art review 2026-12-15:
        // Intro_Room had a pillar 0.3 m from the eye). Closest point of every visible LOD0 triangle near the shot.
        [TestCase("Viewpoint")]
        public void Intro_NothingWithinHalfAMetreOfTheEye(string shot)
        {
            Scene scene = EditorSceneManager.OpenScene(IntroBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Transform eye = null;
                var filters = new System.Collections.Generic.List<MeshFilter>();
                foreach (GameObject g in scene.GetRootGameObjects())
                {
                    foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == shot)
                        {
                            eye = t;
                        }
                    }
                    filters.AddRange(g.GetComponentsInChildren<MeshFilter>(false));
                }
                Assert.IsNotNull(eye, shot);
                // The shot is the seat on the floor; the rig puts the eye StandingEye above it (BoatSeat).
                Vector3 p = eye.position + Vector3.up * IntroBuilder.StandingEye;
                float best = float.MaxValue;
                string nearest = null;
                foreach (MeshFilter mf in filters)
                {
                    var r = mf.GetComponent<MeshRenderer>();
                    if (mf.sharedMesh == null || r == null || !r.enabled || Lod(mf.name) > 0
                        || r.bounds.SqrDistance(p) > 1f)
                    {
                        continue;
                    }
                    Vector3[] v = mf.sharedMesh.vertices;
                    int[] tri = mf.sharedMesh.triangles;
                    Matrix4x4 m = mf.transform.localToWorldMatrix;
                    for (int i = 0; i < tri.Length; i += 3)
                    {
                        float d = Vector3.Distance(p, ClosestOnTriangle(p, m.MultiplyPoint3x4(v[tri[i]]),
                            m.MultiplyPoint3x4(v[tri[i + 1]]), m.MultiplyPoint3x4(v[tri[i + 2]])));
                        if (d < best)
                        {
                            best = d;
                            nearest = mf.name;
                        }
                    }
                }
                Assert.GreaterOrEqual(best, 0.5f, $"{shot}: {nearest} {best:F2} m from the eye");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>LOD index from a "_LODn" name suffix; 0 when there is none.</summary>
        private static int Lod(string name)
        {
            int i = name.LastIndexOf("_LOD", System.StringComparison.Ordinal);
            return i >= 0 && i + 4 < name.Length && char.IsDigit(name[i + 4]) ? name[i + 4] - '0' : 0;
        }

        /// <summary>Closest point to <paramref name="p"/> on triangle abc (Ericson, Real-Time Collision Detection 5.1.5).</summary>
        private static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>Nearest XZ distance from the route segment to any LOD0 (or LOD-less) vertex of <paramref name="name"/>
        /// above the water (y > -0.3 m: what the boat or an oar can meet).</summary>
        private static float NearestToRoute(Scene scene, string name, Vector2 a, Vector2 b)
        {
            Transform root = null;
            foreach (GameObject g in scene.GetRootGameObjects())
            {
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name && root == null)
                    {
                        root = t;
                    }
                }
            }
            Assert.IsNotNull(root, name + " missing in Sea1");
            float best = float.MaxValue;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || (mf.name.Contains("_LOD") && !mf.name.EndsWith("_LOD0")))
                {
                    continue;
                }
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 w = m.MultiplyPoint3x4(v);
                    if (w.y > -0.3f)
                    {
                        best = Mathf.Min(best, SegmentDistance(new Vector2(w.x, w.z), a, b));
                    }
                }
            }
            return best;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Gap between two tops, each a rectangle squared to the room axis (LampRoomLayout.YawTowardAxis: local
        /// X along the wall, local Z toward the axis), by separating axes; negative when they overlap.</summary>
        private static float RectGap(Vector3 ca, Vector2 ha, Vector3 cb, Vector2 hb)
        {
            Vector2[] axesA = Axes(ca);
            Vector2[] axesB = Axes(cb);
            float gap = float.MinValue;
            foreach (Vector2 axis in new[] { axesA[0], axesA[1], axesB[0], axesB[1] })
            {
                float pa = Vector2.Dot(Flat(ca), axis);
                float pb = Vector2.Dot(Flat(cb), axis);
                float ra = ha.x * Mathf.Abs(Vector2.Dot(axesA[0], axis)) + ha.y * Mathf.Abs(Vector2.Dot(axesA[1], axis));
                float rb = hb.x * Mathf.Abs(Vector2.Dot(axesB[0], axis)) + hb.y * Mathf.Abs(Vector2.Dot(axesB[1], axis));
                gap = Mathf.Max(gap, Mathf.Abs(pa - pb) - ra - rb);
            }
            return gap;
        }

        private static Vector2[] Axes(Vector3 centre)
        {
            Quaternion q = Quaternion.Euler(0f, LampRoomLayout.YawTowardAxis(centre), 0f);
            Vector3 x = q * Vector3.right;
            Vector3 z = q * Vector3.forward;
            return new[] { new Vector2(x.x, x.z).normalized, new Vector2(z.x, z.z).normalized };
        }
    }
}
