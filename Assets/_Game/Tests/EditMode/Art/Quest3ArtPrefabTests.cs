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
        private const string WoodHouse = PrefabsDir + "WoodHouse.prefab";
        private const string Ship = PrefabsDir + "Ship1.prefab";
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
        [TestCase("Assets/_Game/Prefabs/Art/WoodHouse.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Ship1.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/FresnelLens_L.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/FresnelLens_M.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/FresnelLens_S.prefab")]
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
                // Per axis with a tolerance: the FBX root's -90° X leaves ~1e-7 float noise in lossyScale.
                Vector3 s = r.transform.lossyScale;
                for (int axis = 0; axis < 3; axis++)
                {
                    Assert.AreEqual(1f, s[axis], 1e-4f, "the hull is not scaled (decision log 2026-12-12)");
                }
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

        private static Bounds RenderBounds(GameObject root, string nameStartsWith)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith(nameStartsWith))
                {
                    continue;
                }
                if (!any)
                {
                    b = r.bounds;
                    any = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
            Assert.IsTrue(any, $"no renderer named {nameStartsWith}* under {root.name}");
            return b;
        }

        // User report 2026-12-12: the island is a thin slab whose flat bottom sits exactly on the water. The rock apron
        // (Art/blender/sea1_props.py) must take it under the surface all around and stay on the lighthouse rock material.
        [Test]
        public void Beacon_IslandBaseGoesUnderTheWaterAllAroundTheIsland()
        {
            GameObject root = Open(Beacon);
            Bounds island = RenderBounds(root, "Island_LOD0");
            Bounds apron = RenderBounds(root, "IslandApron_LOD0");
            Assert.LessOrEqual(apron.min.y, -2f, "the apron ends well under the still water (y = 0)");
            Assert.Greater(apron.size.x, island.size.x + 2f, "the apron is wider than the island");
            Assert.Greater(apron.size.z, island.size.z + 2f, "the apron is longer than the island");
            Assert.AreEqual("LH_Rock", Find(root, "IslandApron_LOD0").GetComponent<Renderer>().sharedMaterial.name);
            Assert.IsNotNull(Find(root, "IslandBoulders_LOD0").GetComponent<MeshCollider>(), "the shore boulders collide");
            Assert.IsNull(Find(root, "IslandApron_LOD0").GetComponent<Collider>(), "the apron does not collide (boat lane at the jetty)");
        }

        // The jetty model keeps the frame the docking logic uses (SeaJourneyDirector: tip at the origin, 10 m along +Z,
        // 1 m half width) and the old deck height (top 0.56 m).
        [Test]
        public void Jetty_KeepsTheDockingFrame_TipAtOriginTenMetresAlongZ()
        {
            GameObject root = Open(PrefabsDir + "Jetty.prefab");
            Bounds b = RenderBounds(root, "Jetty_LOD0");
            Assert.AreEqual(0f, b.min.z, 0.3f, "tip at z = 0");
            Assert.AreEqual(10f, b.max.z, 0.3f, "10 m long");
            Assert.AreEqual(0f, b.center.x, 0.1f, "centred");
            Assert.AreEqual(2.4f, b.size.x, 0.3f, "2 m deck + piles");
            Assert.Less(b.min.y, -1.5f, "piles go under the water");
            BoxCollider deck = root.GetComponent<BoxCollider>();
            Assert.IsNotNull(deck, "deck collider");
            Assert.AreEqual(0.56f, deck.center.y + deck.size.y * 0.5f, 1e-3f, "deck top");
            Assert.AreEqual(2, root.GetComponentInChildren<LODGroup>().lodCount);
        }

        [Test]
        public void Reef_IsLowRocksAroundTheOriginWithACollider()
        {
            GameObject root = Open(PrefabsDir + "Reef.prefab");
            Bounds b = RenderBounds(root, "Reef_LOD0");
            Assert.Less(b.max.y, 0.8f, "low rocks (the boat's eye is at 0.9 m)");
            Assert.Greater(b.max.y, 0.15f, "they break the surface");
            Assert.Less(b.min.y, -0.3f, "and go under it");
            Assert.Less(Mathf.Max(b.extents.x, b.extents.z), 4f, "inside the 8 m reef warning distance");
            Assert.IsNotNull(root.GetComponentInChildren<MeshCollider>());
        }

        // User request 2026-12-12: the models look old (stains, bleached wood, moss, rust). The weathered textures are made
        // outside Assets (Art/blender/weather_textures.py, rowboat_albedo.py); the game must use those, not the delivery.
        [Test]
        public void WeatheredTextures_InAssetsAreTheOnesMadeInArtTextures()
        {
            string projectRoot = System.IO.Directory.GetParent(Application.dataPath).FullName;
            string own = System.IO.Path.Combine(projectRoot, "Art/textures");
            int checkedFiles = 0;
            foreach (string packDir in System.IO.Directory.GetDirectories(own))
            {
                string pack = System.IO.Path.GetFileName(packDir);
                foreach (string file in System.IO.Directory.GetFiles(packDir, "*.png"))
                {
                    string inAssets = System.IO.Path.Combine(projectRoot, TexturesRoot, pack, "Textures", System.IO.Path.GetFileName(file));
                    if (!System.IO.File.Exists(inAssets))
                    {
                        continue;
                    }
                    CollectionAssert.AreEqual(System.IO.File.ReadAllBytes(file), System.IO.File.ReadAllBytes(inAssets),
                        $"{pack}/{System.IO.Path.GetFileName(file)}: run the scene builder (Quest3ArtBuilder.ImportOwnArt)");
                    checkedFiles++;
                }
            }
            Assert.GreaterOrEqual(checkedFiles, 40, "weathered textures of the packs + the rowboat albedo");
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
            // 66 (RowBoat, Radio, LightHouse, LampRoom, MusicBox) + WoodHouse 42 + Ship1 30 + FloorCrack 3 (FC_RawWood;
            // its WH_Floor copy is not imported, WoodHouse's is reused).
            Assert.AreEqual(141, count, "Albedo + Normal + MetallicSmoothness per material set");
        }

        [Test]
        public void WoodHouse_ShowsOnlyTheIntactFloorStage_AndOldPanelsAreOff()
        {
            GameObject root = Open(WoodHouse);
            string[] stages = { "FC_Floor_Normal", "FC_Floor_Crack1", "FC_Floor_Crack2", "FC_Floor_Crack3" };
            Transform first = Find(root, stages[0]);
            Assert.IsNotNull(first, "FloorCrack model missing");
            for (int i = 0; i < stages.Length; i++)
            {
                Transform t = Find(root, stages[i]);
                Assert.IsNotNull(t, stages[i]);
                Assert.AreEqual(i == 0, t.gameObject.activeSelf, $"{stages[i]}: only stage 0 shows at start");
                // README FloorCrack: every stage on the same pivot with the same collider, so the floor stays walkable.
                Assert.AreEqual(0f, (t.position - first.position).magnitude, 1e-4f, stages[i]);
                BoxCollider bc = t.GetComponent<BoxCollider>();
                Assert.IsNotNull(bc, stages[i]);
                Assert.AreEqual(first.GetComponent<BoxCollider>().size, bc.size, stages[i]);
            }
            Assert.IsFalse(Find(root, "WH_Floor_Panel_Normal").gameObject.activeSelf, "replaced by FC_Floor_Normal");
            Assert.IsFalse(Find(root, "WH_Floor_Panel_Cracked").gameObject.activeSelf, "replaced by the FloorCrack stages");
            // README WoodHouse: floor 1.90 m above the water; the panel's top sits there.
            Bounds b = first.GetComponent<Renderer>().bounds;
            Assert.AreEqual(1.90f, b.max.y, 0.03f, "floor panel top height");
        }

        [Test]
        public void WoodHouse_HasWalkableCollidersLodsAndShadowlessLights()
        {
            GameObject root = Open(WoodHouse);
            Assert.IsNotNull(Find(root, "WH_House_LOD0").GetComponent<MeshCollider>());
            Assert.IsNotNull(Find(root, "WH_Dock_LOD0").GetComponent<MeshCollider>());
            Assert.IsNotNull(Find(root, "WH_Door_Mesh").GetComponent<BoxCollider>());
            Assert.AreEqual(3, Find(root, "WH_House").GetComponent<LODGroup>().lodCount);
            Assert.AreEqual(3, Find(root, "WH_Dock").GetComponent<LODGroup>().lodCount);
            Light[] lights = root.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(2, lights.Length);
            foreach (Light l in lights)
            {
                Assert.AreEqual(LightShadows.None, l.shadows, $"{l.name}: point-light shadows are too expensive on Quest");
            }
        }

        [Test]
        public void Ship_IsUprightOnTheWaterline_WithLodsAndHullCollider()
        {
            GameObject root = Open(Ship);
            foreach (string part in new[] { "SH_Ship", "SH_Boom", "SH_Jib" })
            {
                Assert.AreEqual(3, Find(root, part).GetComponent<LODGroup>().lodCount, part);
            }
            Assert.IsNotNull(Find(root, "SH_Ship_LOD0").GetComponent<MeshCollider>());
            // README Ship1: origin = waterline amidships, mast top 13.7 m above it, draft 1.6 m, bow +Z.
            Bounds b = Find(root, "SH_Ship_LOD0").GetComponent<Renderer>().bounds;
            Assert.AreEqual(13.7f, b.max.y, 0.3f, "mast top");
            Assert.AreEqual(-1.6f, b.min.y, 0.2f, "keel");
            Assert.Greater(b.size.z, b.size.x, "length along Z");
        }

        [TestCase("FresnelLens_L", 0.40f)]
        [TestCase("FresnelLens_M", 0.24f)]
        [TestCase("FresnelLens_S", 0.13f)]
        public void FresnelLens_PivotOnFlatBase_OnePieceWithConvexCollider(string name, float diameter)
        {
            GameObject root = Open(PrefabsDir + name + ".prefab");
            Renderer lod0 = null;
            int pieces = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.EndsWith("_LOD0"))
                {
                    lod0 = r;
                    pieces++;
                }
            }
            Assert.AreEqual(1, pieces, "only one lens per prefab");
            Bounds b = lod0.bounds;
            // README FresnelLens: pivot = centre of the flat base, curved face +Y; diameters 40 / 24 / 13 cm.
            Assert.AreEqual(0f, b.min.y, 0.005f, "base on the pivot");
            Assert.AreEqual(0f, b.center.x, 0.005f);
            Assert.AreEqual(0f, b.center.z, 0.005f);
            Assert.AreEqual(diameter, b.size.x, 0.01f, "diameter");
            MeshCollider mc = lod0.GetComponent<MeshCollider>();
            Assert.IsNotNull(mc);
            Assert.IsTrue(mc.convex);
        }
    }
}
