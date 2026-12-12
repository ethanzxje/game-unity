using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Art.Tests
{
    /// <summary>
    /// User requests 2026-12-12: three sea rock outcrops (Art/blender/sea_rocks.py) and the lamp room's old chipped
    /// repair table (Art/blender/repair_table.py) as built by Quest3ArtBuilder.
    /// </summary>
    public sealed class OwnPropsPrefabTests
    {
        // Quest3ArtBuilder.PrefabsDir / SeaRocks / RepairTablePrefab (the test assembly does not reference the Editor one).
        private const string PrefabsDir = "Assets/_Game/Prefabs/Art";
        private static readonly string[] SeaRocks = { "SeaRocks_A", "SeaRocks_B", "SeaRocks_C" };
        private const string RepairTablePrefab = PrefabsDir + "/RepairTable.prefab";

        [Test]
        public void SeaRocks_ThreePrefabs_TwoLods_Collider_DifferentSizes()
        {
            var triangles = new int[3];
            for (int i = 0; i < 3; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/" + SeaRocks[i] + ".prefab");
                Assert.IsNotNull(prefab, SeaRocks[i] + ": run the scene builder.");
                LODGroup lods = prefab.GetComponentInChildren<LODGroup>();
                Assert.IsNotNull(lods);
                Assert.AreEqual(2, lods.lodCount);
                Assert.IsNotNull(prefab.GetComponentInChildren<MeshCollider>(), "the boat bumps into the rocks");
                Mesh lod0 = lods.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh;
                triangles[i] = lod0.triangles.Length / 3;
                Assert.Less(lod0.bounds.min.y, -1f, "rocks reach under the waves");
                Assert.Greater(lod0.bounds.max.y, 4f, "each outcrop has a stack 4 m+ above the water");
            }
            Assert.Less(triangles[0], triangles[1], "A (3 rocks) < B (5 rocks)");
            Assert.Less(triangles[1], triangles[2], "B (5 rocks) < C (8 rocks)");
        }

        [Test]
        public void RepairTable_TopAt074_TexturedOldWood()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RepairTablePrefab);
            Assert.IsNotNull(prefab, "run the scene builder");
            BoxCollider top = prefab.GetComponent<BoxCollider>();
            Assert.IsNotNull(top);
            Assert.AreEqual(0.74f, top.center.y + top.size.y * 0.5f, 0.005f, "top surface where the props stand");
            Renderer r = prefab.GetComponentInChildren<Renderer>();
            Bounds b = InRoot(r.GetComponent<MeshFilter>().sharedMesh.bounds, r.transform, prefab.transform);
            Assert.AreEqual(0.74f, b.max.y, 0.01f, "model top on the collider top");
            Assert.AreEqual(0f, b.min.y, 0.01f, "feet on the floor");
            Assert.AreEqual(0.6f, b.size.x, 0.01f);
            Assert.AreEqual(0.5f, b.size.z, 0.01f);
            Material m = r.sharedMaterial;
            Assert.IsNotNull(m.GetTexture("_BaseMap"), "baked old-wood albedo");
            Assert.IsNotNull(m.GetTexture("_BumpMap"), "chips and scratches in the normal map");
            Assert.IsNotNull(m.GetTexture("_MetallicGlossMap"));
        }

        /// <summary>Mesh bounds in the prefab root's frame (prefab assets have no renderer bounds).</summary>
        private static Bounds InRoot(Bounds local, Transform t, Transform root)
        {
            Matrix4x4 m = root.worldToLocalMatrix * t.localToWorldMatrix;
            var b = new Bounds(m.MultiplyPoint3x4(local.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                b.Encapsulate(m.MultiplyPoint3x4(c));
            }
            return b;
        }
    }
}
