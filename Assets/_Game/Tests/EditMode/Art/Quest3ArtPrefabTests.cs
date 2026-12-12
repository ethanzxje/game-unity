using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Art.Tests
{
    /// <summary>
    /// The art prefabs built from the modeler's Quest 3 packages (Quest3ArtBuilder): paths other code depends on, the
    /// boat visual (RowBoatEdit1 unscaled, its two oars in the oar frame), an unscaled radio, the lamp room anchors and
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

        // RowBoatEdit1 unscaled (02-gameplay.md Numbers: 3.42 × 1.4 m with stem and transom), length along Z, beam
        // along X, stem tip 1.82 m ahead of the origin, keel 0.106 m under it (draft at rest); tolerance 5 cm.
        private const float Length = 3.42f;
        private const float HalfBeam = 0.70f;
        private const float BowAhead = 1.82f;
        private const float DesignDraft = 0.106f;
        private const float Tolerance = 0.05f;

        // OarTuning as built (02-gameplay.md Numbers): pin → handle end 0.47 m, pin → blade tip 1.73 m.
        private const float OarHandleEnd = 0.47f;
        private const float OarOutboard = 1.73f;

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
        [TestCase("Assets/_Game/Prefabs/Art/OilLantern.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Matchbox.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Matchstick.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Mirror.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Rock1.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Hand_L.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/Hand_R.prefab")]
        [TestCase("Assets/_Game/Prefabs/Art/RowBoatEdit1.prefab")]
        public void ArtPrefab_ExistsAndRendersSomething(string path)
        {
            GameObject root = Open(path);
            Assert.IsNotEmpty(new List<Renderer>(Visible(root)), $"{path} has no visible renderer");
        }

        [Test]
        public void RowboatVisual_ShowsBothOars_UnscaledInTheOarFrame()
        {
            GameObject root = Open(RowboatVisual);
            foreach (string name in new[] { "RB2_Oar_L", "RB2_Oar_R" })
            {
                Transform oar = Find(root, name);
                Assert.IsNotNull(oar, $"model hierarchy changed: {name} missing");
                Transform meshNode = Find(root, name + "_Mesh");
                Assert.IsNotNull(meshNode, $"model hierarchy changed: {name}_Mesh missing");
                Renderer renderer = meshNode.GetComponent<Renderer>();
                Assert.IsTrue(renderer.enabled && renderer.gameObject.activeInHierarchy, $"{name} must be visible (02-gameplay.md rule 4)");
                Assert.AreEqual(1f, meshNode.lossyScale.x, 1e-4f);

                // Oar frame (OarMath): origin at the pin, +Y along the shaft to the handle, +Z the blade normal, +X
                // across the blade. The mesh must lie in it with the handle end and the blade tip where OarTuning has
                // them, and the blade thin along Z.
                Vector3[] vertices = meshNode.GetComponent<MeshFilter>().sharedMesh.vertices;
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                float bladeThickness = 0f, bladeWidth = 0f;
                foreach (Vector3 v in vertices)
                {
                    Vector3 p = oar.InverseTransformPoint(meshNode.TransformPoint(v));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                    if (p.y < -OarOutboard + 0.4f)
                    {
                        bladeThickness = Mathf.Max(bladeThickness, Mathf.Abs(p.z));
                        bladeWidth = Mathf.Max(bladeWidth, Mathf.Abs(p.x));
                    }
                }
                Assert.AreEqual(OarHandleEnd, max.y, 0.01f, $"{name}: handle end along the oar frame's +Y");
                Assert.AreEqual(-OarOutboard, min.y, 0.01f, $"{name}: blade tip along the oar frame's -Y");
                Assert.Less(bladeThickness, 0.02f, $"{name}: the blade's thin side is not on the oar frame's Z");
                Assert.Greater(bladeWidth, 0.05f, $"{name}: the blade does not lie across the oar frame's X");
                Vector3 grip = oar.InverseTransformPoint(Find(root, name + "_Grip").position);
                Assert.AreEqual(1f, grip.normalized.y, 1e-3f, $"{name}: the model's grip node is not on the shaft");
                Assert.AreEqual(0.40f, grip.y, 0.05f, $"{name}: the model's grip is where the hand holds the oar (inboard 0.40 m)");
            }
            // The oarlocks of the model: 0.665 m off the centre line (README; OarTuning pin).
            Assert.AreEqual(-0.665f, Find(root, "RB2_Oar_L").position.x, 0.002f, "RB2_Oar_L is the port oar on its oarlock");
            Assert.AreEqual(0.665f, Find(root, "RB2_Oar_R").position.x, 0.002f, "RB2_Oar_R is the starboard oar on its oarlock");
        }

        [Test]
        public void RowboatVisual_HullIsTheModelUnscaled()
        {
            GameObject root = Open(RowboatVisual);
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in Visible(root))
            {
                if (!r.name.StartsWith("RB2_Boat", System.StringComparison.Ordinal))
                {
                    continue; // hull only: the oars reach past it, the radio stands on it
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
            // ...and fills it (catches a model fitted on the wrong axes).
            Assert.GreaterOrEqual(b.size.x, 2f * (HalfBeam - Tolerance), $"beam {b.size.x:F3}");
            Assert.AreEqual(Length, b.size.z, Tolerance, $"length {b.min.z:F3}..{b.max.z:F3}");
            Assert.AreEqual(BowAhead, b.max.z, Tolerance, "the bow is the +Z end (stem tip)");
            // Boat frame: the keel is the draft at rest under the origin (the waterline), BoatBuilder.DesignDraft.
            Assert.AreEqual(-DesignDraft, b.min.y, 0.005f, "keel under the waterline");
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
            // RowBoatEdit1 has no radio socket: the radio stands on the foredeck, inside the gunwales, above the water.
            Transform mount = Find(root, "Radio_Mount");
            Assert.IsNotNull(mount, "Radio_Mount missing");
            Assert.Less(Mathf.Abs(mount.position.x), 0.45f, "radio inside the gunwales");
            Assert.Greater(mount.position.y, 0.3f, "radio on the foredeck, not on the floor boards");
            Assert.Greater(mount.position.z, 0.8f, "radio ahead of the rower");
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
        public void LampRoom_IsTheModelersV3Or4_WithTheDisplayTableAndNoRug()
        {
            // The modeler's lamp room v3 (user 2026-12-12; README): 12 materials, LR_TableWood new, LR_Cloth gone, interior
            // Ø 4.4 m; our own Ø 6 m widening (LampRoom_Wide.fbx) is no longer imported.
            GameObject root = Open(LampRoom);
            var names = new HashSet<string>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null)
                    {
                        names.Add(m.name);
                    }
                }
            }
            Assert.IsTrue(names.Contains("LR_TableWood"), "display table material missing");
            Assert.IsFalse(names.Contains("LR_Cloth"), "the rug is not in v3");
            string wide = TexturesRoot + "/LampRoom/Models/LampRoom_Wide.fbx";
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<Object>(wide), "the widened copy must be gone");
            var table = AssetDatabase.LoadAssetAtPath<Material>(TexturesRoot.Replace("Models", "Materials") + "/LampRoom/LR_TableWood.mat");
            Assert.IsNotNull(table, "LR_TableWood.mat not built");
            Assert.IsNotNull(table.GetTexture("_BaseMap"), "LR_TableWood has no albedo");
            Assert.IsNotNull(table.GetTexture("_BumpMap"), "LR_TableWood has no normal map");
        }

        [Test]
        public void LampRoom_SpawnAndSocketAreWhereTheLayoutHasThem()
        {
            // MyVrGame.Puzzle.LampRoomLayout holds the numbers measured on the FBX (the import mirrors Blender X).
            GameObject root = Open(LampRoom);
            Vector3 spawn = Find(root, "Spawn_Point").position;
            Assert.AreEqual(0f, Vector2.Distance(new Vector2(spawn.x, spawn.z), new Vector2(MyVrGame.Puzzle.LampRoomLayout.ModelSpawn.x, MyVrGame.Puzzle.LampRoomLayout.ModelSpawn.z)), 0.1f, "Spawn_Point");
            Vector3 socket = Find(root, "MusicBox_Socket").position;
            Assert.AreEqual(0f, Vector3.Distance(socket, MyVrGame.Puzzle.LampRoomLayout.MusicBox), 0.1f, "MusicBox_Socket");
            Vector3 pivot = Find(root, "Lens_Pivot").position;
            Assert.AreEqual(0f, Vector2.Distance(new Vector2(pivot.x, pivot.z), Vector2.zero), 0.01f, "Lens_Pivot on the axis");
            Transform wall = Find(root, "Collider_Room");
            Assert.IsNotNull(wall.GetComponent<MeshCollider>(), "room collider");
        }

        [Test]
        public void LampRoom_V4_HasTheVendorLensWithItsHoleSlotsAndTheThreeSparePieces()
        {
            // The modeler's v4 (README ban 4): Lens_Glass/Lens_Frame with a Ø 45 cm hole, LensSlot_L/M/S under Lens_Pivot at the hole
            // centre, three nested pieces on the display table whose pivots are the hole centres of each piece.
            GameObject root = Open(LampRoom);
            Transform pivot = Find(root, "Lens_Pivot");
            Assert.IsNotNull(Find(root, "Lens_Glass"), "Lens_Glass missing");
            Assert.IsNotNull(Find(root, "Lens_Frame"), "Lens_Frame missing");
            Vector3 hole = Find(root, "LensSlot_L").position;
            Assert.AreEqual(MyVrGame.Puzzle.LampRoomLayout.LensHoleHeight, hole.y, 0.02f, "hole height");
            Assert.AreEqual(MyVrGame.Puzzle.LampRoomLayout.LensHoleRadius, Vector2.Distance(new Vector2(hole.x, hole.z), Vector2.zero), 0.02f, "hole distance from the axis");
            Assert.AreEqual(0f, hole.x, 0.02f, "the hole faces the door (+Z) at the start");
            Assert.Greater(hole.z, 0f, "door side");
            string[] slotNames = { "LensSlot_L", "LensSlot_M", "LensSlot_S" };
            string[] pieceNames = { "Prop_SpareLens_L", "Prop_SpareLens_M", "Prop_SpareLens_S" };
            for (int i = 0; i < 3; i++)
            {
                Transform slot = Find(root, slotNames[i]);
                Assert.IsNotNull(slot, $"{slotNames[i]} missing");
                Assert.IsTrue(slot.IsChildOf(pivot), $"{slotNames[i]} must turn with the lens (under Lens_Pivot)");
                Assert.AreEqual(0f, Vector3.Distance(slot.position, hole), 0.005f, $"{slotNames[i]} at the hole centre");
                Transform piece = Find(root, pieceNames[i]);
                Assert.IsNotNull(piece, $"{pieceNames[i]} missing");
                float d = MyVrGame.Puzzle.LampRoomLayout.SpareLensDiameters[i];
                // Lying on the display table: pivot where the layout says, disc of Ø d flat on the 0.52 m top.
                Assert.AreEqual(0f, Vector3.Distance(piece.position, MyVrGame.Puzzle.LampRoomLayout.SpareLensHomes[i]), 0.02f, $"{pieceNames[i]} home on the table");
                Bounds lying = piece.GetComponent<Renderer>().bounds;
                // Diameter from the mesh's own bounds (the two largest local extents): the world box of a disc turned about Y
                // on the table is wider than the disc (Ø 0.443 at 45° gave 0.627, 2026-12-12).
                Vector3 local = Vector3.Scale(piece.GetComponent<MeshFilter>().sharedMesh.bounds.size, piece.lossyScale);
                float[] ext = { Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z) };
                System.Array.Sort(ext);
                Assert.AreEqual(d, ext[2], 0.02f, $"{pieceNames[i]} diameter");
                Assert.AreEqual(d, ext[1], 0.02f, $"{pieceNames[i]} diameter (round)");
                Assert.Less(lying.size.y, 0.5f * d, $"{pieceNames[i]} lies flat");
                Assert.AreEqual(0.52f, lying.min.y, 0.01f, $"{pieceNames[i]} rests on the table top");
                // Pivot = hole centre, so taking the slot's pose seats it: the disc then faces the door like the hole, centred on it.
                piece.SetPositionAndRotation(slot.position, slot.rotation);
                Bounds seated = piece.GetComponent<Renderer>().bounds;
                Assert.Less(seated.size.z, 0.6f * Mathf.Min(seated.size.x, seated.size.y), $"{pieceNames[i]} seated: a disc facing the door");
                Assert.AreEqual(0f, Vector3.Distance(seated.center, slot.position), 0.05f, $"{pieceNames[i]} seated: centred on the hole");
            }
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
            // 66 (RowBoat, Radio, LightHouse, LampRoom, MusicBox; lamp room v3: LR_Cloth out, LR_TableWood in, still 9 sets) + WoodHouse 42 + Ship1 30 + FloorCrack 3 (FC_RawWood;
            // its WH_Floor copy is not imported, WoodHouse's is reused) + second delivery 45 (Hands 3, OilLantern 6,
            // Matchstick 6, Matchbox 3, Mirror 12, Rock1 3, RowBoatEdit1 12) + own RepairTable 3 (RT_Wood, baked by
            // Art/blender/repair_table.py, 2026-12-12).
            Assert.AreEqual(189, count, "Albedo + Normal + MetallicSmoothness per material set");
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

        private static Bounds VisibleBounds(GameObject root, string nameFilter = null)
        {
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in Visible(root))
            {
                if (nameFilter != null && !r.name.StartsWith(nameFilter, System.StringComparison.Ordinal))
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
            Assert.IsTrue(any, $"{root.name}: no visible renderer matching '{nameFilter}'");
            return b;
        }

        // Second delivery (drive 2026-12-12): real-world size, pivot and facing from each pack's README, tolerance 1 cm
        // (props) or 5 cm (rock, boat). Catches an axis-conversion or unit change in the import.
        [TestCase("OilLantern", 0.361f, 0f, 0.01f)]
        [TestCase("Matchbox", 0.016f, 0f, 0.002f)]
        [TestCase("Mirror", 0.435f, 0f, 0.01f)]
        [TestCase("Rock1", 2.928f, -0.124f, 0.05f)]
        public void SecondDelivery_UprightUnscaled_PivotAtTheBase(string name, float height, float minY, float tolerance)
        {
            GameObject root = Open(PrefabsDir + name + ".prefab");
            Bounds b = VisibleBounds(root);
            Assert.AreEqual(height, b.size.y, tolerance, $"{name}: height (Y up, metres)");
            Assert.AreEqual(minY, b.min.y, tolerance, $"{name}: pivot at the base");
            Assert.AreEqual(0f, b.center.x, tolerance + b.size.x * 0.05f, $"{name}: pivot centred in X");
        }

        [Test]
        public void Matchbox_DrawerSlidesAlongZ_ClosedInThePrefab()
        {
            GameObject root = Open(PrefabsDir + "Matchbox.prefab");
            Bounds b = VisibleBounds(root);
            Assert.AreEqual(0.052f, b.size.z, 0.002f, "52 mm long along Z (the drawer opens toward +Z)");
            Assert.AreEqual(0.0365f, b.size.x, 0.002f, "36.5 mm wide");
            Assert.IsNotNull(Find(root, "Drawer").GetComponent<LODGroup>(), "drawer LODs move with the drawer");
            Assert.IsNotNull(Find(root, "Sleeve").GetComponent<LODGroup>());
        }

        [Test]
        public void Matchstick_46mmAlongZ_HeadTowardPlusZ()
        {
            GameObject root = Open(PrefabsDir + "Matchstick.prefab");
            Bounds b = VisibleBounds(root);
            Assert.AreEqual(0.046f, b.size.z, 0.002f);
            Assert.Greater(Find(root, "Head_Tip").position.z, 0.02f, "red head at +Z (README)");
        }

        [Test]
        public void Mirror_PivotsAndFrontFacePlusZ()
        {
            GameObject root = Open(PrefabsDir + "Mirror.prefab");
            Transform yaw = Find(root, "Yaw_Pivot");
            Transform pitch = Find(root, "Pitch_Pivot");
            Assert.IsNotNull(yaw);
            Assert.IsNotNull(pitch);
            Assert.AreEqual(0.30f, pitch.position.y, 0.01f, "mirror centre / knob axis 30 cm above the base");
            Bounds front = Find(root, "Mirror_Front").GetComponent<Renderer>().bounds;
            Bounds back = Find(root, "Mirror_Back").GetComponent<Renderer>().bounds;
            Assert.Greater(front.center.z, back.center.z, "front face toward +Z (README)");
        }

        [TestCase("Hand_L.fbx")]
        [TestCase("Hand_R.fbx")]
        public void Hands_HaveOpenAndGripPoses(string fbx)
        {
            var clips = new List<string>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(TexturesRoot + "/Hands/Models/" + fbx))
            {
                if (o is AnimationClip c && !c.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                {
                    clips.Add(c.name);
                }
            }
            CollectionAssert.IsSupersetOf(clips, new[] { "Open", "Grip" });
        }

        [TestCase("Hand_L")]
        [TestCase("Hand_R")]
        public void Hand_WristPivot_FingersTowardPlusZ(string name)
        {
            GameObject root = Open(PrefabsDir + name + ".prefab");
            Bounds b = VisibleBounds(root);
            Assert.Greater(b.max.z, -b.min.z, "fingers reach further along +Z than the sleeve along -Z (README)");
            Assert.AreEqual(0.285f, b.size.z, 0.02f, "wrist to fingertip + sleeve, unscaled");
        }

        [Test]
        public void RowBoatEdit1_HullUnscaled_3_4By1_4m()
        {
            GameObject root = Open(PrefabsDir + "RowBoatEdit1.prefab");
            Bounds hull = VisibleBounds(root, "RB2_Boat_LOD0");
            Assert.AreEqual(3.42f, hull.size.z, 0.05f, "length incl. bow block and transom (README)");
            Assert.AreEqual(1.40f, hull.size.x, 0.05f, "beam over the gunwales (README)");
            Assert.IsNotNull(Find(root, "RB2_Oar_L"));
            Assert.IsNotNull(Find(root, "RB2_Oar_R"));
        }
    }
}
