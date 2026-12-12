using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Art.Tests
{
    /// <summary>
    /// User request 2026-12-12 (the Fresnel pieces fit into the big lens; its bands must not intersect): the PuzzleLens
    /// prefab built by Quest3ArtBuilder from Art/blender/puzzle_lens.py (02-gameplay.md §5 lens panel row, 09 budget).
    /// </summary>
    public sealed class PuzzleLensPrefabTests
    {
        // Quest3ArtBuilder.PuzzleLensPrefab / LensGlassMaterial (the test assembly does not reference the Editor one).
        private const string PrefabPath = "Assets/_Game/Prefabs/Art/PuzzleLens.prefab";
        private const string LensGlass = "Assets/_Game/Art/Materials/Quest3/LampRoom/LR_LensGlass.mat";

        private GameObject Open()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "run the scene builder (Quest3ArtBuilder)");
            return prefab;
        }

        private static int Triangles(MeshFilter f) => f.sharedMesh.triangles.Length / 3;

        [Test]
        public void PuzzleLens_SixtyPanelsWithSockets_EachUnderAThousandTriangles()
        {
            GameObject root = Open();
            int panels = 0;
            int sockets = 0;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Panel_b", System.StringComparison.Ordinal))
                {
                    panels++;
                    Assert.Less(Triangles(t.GetComponent<MeshFilter>()), 1000, t.name);
                }
                else if (t.name.StartsWith("Socket_b", System.StringComparison.Ordinal))
                {
                    sockets++;
                }
            }
            Assert.AreEqual(60, panels, "bands 0-4 x 12 segments");
            Assert.AreEqual(60, sockets, "one Socket_b{band}_s{segment} per panel");
        }

        [Test]
        public void PuzzleLens_WholeLens_UnderFifteenThousandTriangles()
        {
            int tris = 0;
            foreach (MeshFilter f in Open().GetComponentsInChildren<MeshFilter>(true))
            {
                tris += Triangles(f);
            }
            Assert.LessOrEqual(tris, 15000, "Quest budget for the big lens (LOD0)");
        }

        [Test]
        public void PuzzleLens_Panels_SitInStandingReachAroundTheAxis()
        {
            // The lens base is 0.86 m above the floor (Lens_Pivot); eligible panel centres are 0.8-1.7 m above it.
            GameObject root = Open();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Panel_b", System.StringComparison.Ordinal))
                {
                    continue;
                }
                Vector3 p = t.position - root.transform.position;
                float radial = new Vector2(p.x, p.z).magnitude;
                Assert.Greater(p.y + 0.86f, 0.8f, t.name);
                Assert.Less(p.y + 0.86f, 1.7f, t.name);
                Assert.That(radial, Is.InRange(0.45f, 0.8f), t.name + " is on the lens' surface");
            }
        }

        [Test]
        public void PuzzleLens_GlassIsTheRoomsOpaqueLensGlass_BrassIsUntextured()
        {
            var glass = AssetDatabase.LoadAssetAtPath<Material>(LensGlass);
            Assert.IsNotNull(glass);
            foreach (Renderer r in Open().GetComponentsInChildren<Renderer>(true))
            {
                bool isGlass = r.name.StartsWith("Panel_b", System.StringComparison.Ordinal) || r.name == "Lens_GlassStatic";
                Assert.IsNotNull(r.sharedMaterial, r.name);
                if (isGlass)
                {
                    Assert.AreSame(glass, r.sharedMaterial, r.name);
                }
                else
                {
                    Assert.AreNotSame(glass, r.sharedMaterial, r.name);
                    Assert.IsNull(r.sharedMaterial.GetTexture("_BaseMap"), "brass has no UVs, so no texture");
                }
            }
        }

        [Test]
        public void PuzzleLens_OutlineMatchesTheVendorLens_PivotAtTheBase()
        {
            GameObject root = Open();
            Bounds all = default;
            bool first = true;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Bounds b = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one;
                    Vector3 p = root.transform.InverseTransformPoint(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, corner)));
                    if (first)
                    {
                        all = new Bounds(p, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        all.Encapsulate(p);
                    }
                }
            }
            Assert.AreEqual(1.6f, Mathf.Max(all.size.x, all.size.z), 0.2f, "Ø 1.5 m like the vendor lens (brass base 1.6 m)");
            Assert.Greater(all.min.y, -0.1f, "the pivot is at the base");
            Assert.Greater(all.max.y, 2.0f, "about 2 m tall");
        }
    }
}
