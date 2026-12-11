using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Art.Tests
{
    /// <summary>
    /// The art prefabs built from the modeler's Quest 3 packages (Quest3ArtBuilder): paths other code depends on, the
    /// boat visual fitted to the 3.0 × 0.85 m design hull without oars, an unscaled radio, the lamp room anchors and
    /// the import settings that matter on Quest (opaque lens glass, ASTC on Android).
    /// </summary>
    public sealed class Quest3ArtPrefabTests
    {
        private const string PrefabsDir = "Assets/_Game/Prefabs/Art/";
        private const string RowboatVisual = PrefabsDir + "Rowboat_Visual.prefab";
        private const string Radio = PrefabsDir + "Radio.prefab";
        private const string LampRoom = PrefabsDir + "LampRoom_Interior.prefab";
        private const string Beacon = PrefabsDir + "Beacon_Lighthouse.prefab";
        private const string TexturesRoot = "Assets/_Game/Art/Models/Quest3";
        private const string LensGlass = "Assets/_Game/Art/Materials/Quest3/LampRoom/LR_LensGlass.mat";

        // The model unscaled (02-gameplay.md Numbers: 3.3 × 1.4 m), length along Z, beam along X; tolerance 5 cm.
        private const float HalfLength = 1.66f;
        private const float HalfBeam = 0.70f;
        private const float Tolerance = 0.05f;

        private readonly List<GameObject> opened = new List<GameObject>();

        [TearDown]
        public void Unload()
        {
            foreach (GameObject go in opened)
            {
                PrefabUtility.UnloadPrefabContents(go);
            }
            opened.Clear();
        }

        private GameObject Open(string path)
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(path), $"{path} missing");
            GameObject go = PrefabUtility.LoadPrefabContents(path);
            opened.Add(go);
            return go;
        }

        private static Transform Find(GameObject root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            return null;
        }

        private static IEnumerable<Renderer> Visible(GameObject root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.enabled && r.gameObject.activeInHierarchy)
                {
                    yield return r;
                }
            }
        }

        [TestCase("Assets/_Game/Prefabs/Art/Radio.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/MusicBox.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/LampRoom_Interior.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Rowboat_Visual.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Beacon_Lighthouse.prefab")]
        public void ArtPrefab_ExistsAndRendersSomething(string path)
        {
            GameObject root = Open(path);
            Assert.IsNotEmpty(new List<Renderer>(Visible(root)), $"{path} has no visible renderer");
        }

        [Test]
        public void RowboatVisual_ShowsBothOars_UnscaledInTheOarFrame()
        {
            GameObject root = Open(RowboatVisual);
            foreach (string name in new[] { "Oar_L", "Oar_R" })
            {
                Transform oar = Find(root, name);
                Assert.IsNotNull(oar, $"model hierarchy changed: {name} missing");
                Assert.IsNotNull(oar.GetComponent<LODGroup>(), $"{name}: the 3 LOD meshes need a LODGroup or all draw at once");
                Renderer lod0 = Find(root, name + "_LOD0").GetComponent<Renderer>();
                Assert.IsTrue(lod0.enabled && lod0.gameObject.activeInHierarchy, $"{name} must be visible (02-gameplay.md rule 4)");
                Assert.AreEqual(1f, lod0.transform.lossyScale.x, 1e-4f);
                // Oar frame (OarMath): +Y along the shaft to the handle → the mesh's long axis (its X) lies on the node's Y.
                Vector3 shaft = oar.InverseTransformDirection(lod0.transform.right);
                Assert.AreEqual(1f, shaft.y, 1e-3f, $"{name}: mesh shaft axis not on the oar frame's +Y");
            }
            Assert.Less(Find(root, "Oar_L").position.x, 0f, "Oar_L is the port oar");
            Assert.Greater(Find(root, "Oar_R").position.x, 0f, "Oar_R is the starboard oar");
        }

        [Test]
        public void RowboatVisual_HullIsTheModelUnscaled()
        {
            GameObject root = Open(RowboatVisual);
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in Visible(root))
            {
                if (!r.name.StartsWith("Boat_", System.StringComparison.Ordinal))
                {
                    continue; // hull only: the oars reach past it, the radio sits inside
                }
                Assert.AreEqual(Vector3.one, r.transform.lossyScale, "the hull is not scaled (decision log 2026-12-12)");
                Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                Matrix4x4 m = root.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Vector3 c = mesh.bounds.center;
                Vector3 e = mesh.bounds.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(c + new Vector3(
                        (i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                    if (!any)
                    {
                        b = new Bounds(p, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        b.Encapsulate(p);
                    }
                }
            }
            Assert.IsTrue(any);
            Assert.LessOrEqual(Mathf.Max(-b.min.x, b.max.x), HalfBeam + Tolerance, $"beam {b.min.x:F3}..{b.max.x:F3}");
            Assert.LessOrEqual(Mathf.Max(-b.min.z, b.max.z), HalfLength + Tolerance, $"length {b.min.z:F3}..{b.max.z:F3}");
            // ...and fills it (catches a model fitted on the wrong axes).
            Assert.GreaterOrEqual(b.size.x, 2f * (HalfBeam - Tolerance), $"beam {b.size.x:F3}");
            Assert.GreaterOrEqual(b.size.z, 2f * (HalfLength - Tolerance), $"length {b.size.z:F3}");
        }

        [Test]
        public void RowboatVisual_RadioIsUnscaledAndBoatHasNoColliders()
        {
            GameObject root = Open(RowboatVisual);
            Transform radio = Find(root, "Radio");
            Assert.IsNotNull(radio, "Radio.prefab instance missing");
            Vector3 s = radio.lossyScale;
            Assert.AreEqual(1f, s.x, 1e-4f);
            Assert.AreEqual(1f, s.y, 1e-4f);
            Assert.AreEqual(1f, s.z, 1e-4f);
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                Assert.IsFalse(c.enabled, $"{c.name}: an enabled collider would join the boat's physics body");
            }
        }

        [Test]
        public void LampRoom_KeepsAnchorsAndMusicBoxSitsUprightOnSocket()
        {
            GameObject root = Open(LampRoom);
            foreach (string n in new[] { "Spawn_Point", "Lens_Pivot", "Door_Pivot", "Crank_Pivot", "Beacon" })
            {
                Assert.IsNotNull(Find(root, n), $"{n} missing");
            }
            Transform socket = Find(root, "MusicBox_Socket");
            Assert.IsNotNull(socket);
            Transform box = socket.Find("MusicBox");
            Assert.IsNotNull(box, "MusicBox.prefab not nested under MusicBox_Socket");
            Assert.AreEqual(0f, box.localPosition.magnitude, 1e-5f);
            Assert.Greater(Vector3.Dot(box.up, Vector3.up), 0.999f, "music box not upright");
            Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(box.gameObject));
            Assert.AreEqual(PrefabsDir + "MusicBox.prefab", PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(box.gameObject));
        }

        [Test]
        public void Beacon_HasLensBeaconDoorAndNoOldLampRoom()
        {
            GameObject root = Open(Beacon);
            foreach (string n in new[] { "Lens", "Beacon", "Door", "Lighthouse", "Island" })
            {
                Assert.IsNotNull(Find(root, n), $"{n} missing");
            }
            Assert.IsNull(Find(root, "LampRoom"));
            Assert.IsNull(Find(root, "FresnelLenses"));
        }

        [Test]
        public void LensGlassMaterial_IsOpaque()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LensGlass);
            Assert.IsNotNull(mat);
            Assert.AreEqual(0f, mat.GetFloat("_Surface"));
            Assert.IsFalse(mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"));
            Assert.Less(mat.renderQueue, (int)UnityEngine.Rendering.RenderQueue.AlphaTest);
            Assert.GreaterOrEqual(mat.GetFloat("_Smoothness"), 0.9f);
        }

        [Test]
        public void Quest3Textures_UseAstcOnAndroid()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                TextureImporterPlatformSettings a = ti.GetPlatformTextureSettings("Android");
                bool normal = path.EndsWith("_Normal.png");
                Assert.IsTrue(a.overridden, path);
                Assert.AreEqual(normal ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6, a.format, path);
                Assert.AreEqual(normal ? TextureImporterType.NormalMap : TextureImporterType.Default, ti.textureType, path);
                Assert.LessOrEqual(a.maxTextureSize, 2048, path);
                count++;
            }
            Assert.AreEqual(66, count, "Albedo + Normal + MetallicSmoothness per material set");
        }
    }
}
