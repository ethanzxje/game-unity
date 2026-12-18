using System.Collections.Generic;
using System.Linq;
using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Art.Tests
{
    /// <summary>
    /// The art prefabs built from the modeler's Quest 3 packages (Quest3ArtBuilder): paths other code depends on, the
    /// boat visual (RowBoatEdit1 unscaled, its two oars in the oar frame), an unscaled radio, the lamp room anchors and
    /// the import settings that matter on Quest (polished prisms, ASTC on Android).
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

        [TestCase(Quest3ArtBuilder.WoodHousePrefab)]
        [TestCase(Quest3ArtBuilder.ShipPrefab)]
        [TestCase(Quest3ArtBuilder.MatchboxPrefab)]
        [TestCase(RowboatVisual)]
        [TestCase(Quest3ArtBuilder.RowBoatEdit1Prefab)]
        [TestCase(Quest3ArtBuilder.OilLanternPrefab)]
        [TestCase(Quest3ArtBuilder.Rock1Prefab)]
        public void MovingParts_OneLodOwnerPerRenderer(string path)
        {
            var owners = new Dictionary<Renderer, LODGroup>();
            foreach (var group in Open(path).GetComponentsInChildren<LODGroup>(true))
            foreach (var lod in group.GetLODs())
            foreach (var renderer in lod.renderers)
            {
                if (owners.TryGetValue(renderer, out var owner))
                    Assert.AreSame(owner, group, renderer.name);
                owners[renderer] = group;
            }
            Assert.IsNotEmpty(owners);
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
        public void RowboatVisual_HasNoMountedRadioOrEnabledColliders()
        {
            GameObject root = Open(RowboatVisual);
            Assert.IsNull(Find(root, "Radio_Mount"));
            Assert.IsNull(Find(root, "Radio"));
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                Assert.IsFalse(c.enabled, $"{c.name} would join the boat's physics body");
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

        // World look pass 2026-12-15 (user: "side on, from the jetty, it reads as one piece"; 04-art-direction.md
        // "World scale": islet rim 1.5-4 m): sea-stone outcrops round the islet's shore, taller than the 1.7 m slab, in the
        // shared SR_Rock, colliding, within the islet base budget (<= 24 k with the apron and boulders).
        [Test]
        public void Beacon_IslandRimOutcropsStandRoundTheShore()
        {
            GameObject root = Open(Beacon);
            Bounds island = RenderBounds(root, "Island_LOD0");
            Bounds rim = RenderBounds(root, "IslandRim_LOD0");
            Assert.That(rim.max.y, Is.InRange(2.5f, 4.2f), "rim rocks stand above the 1.7 m slab");
            Assert.Less(rim.min.y, -1f, "and reach under the water");
            Assert.Greater(rim.size.x, island.size.x, "round the shore, not on top");
            Transform lod0 = Find(root, "IslandRim_LOD0");
            Assert.AreEqual("SR_Rock", lod0.GetComponent<Renderer>().sharedMaterial.name);
            Assert.IsNotNull(lod0.GetComponent<MeshCollider>(), "the boat bumps into the rim");
            int tris = lod0.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3
                + Find(root, "IslandApron_LOD0").GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3
                + Find(root, "IslandBoulders_LOD0").GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            Assert.LessOrEqual(tris, 24000, "islet base LOD0 budget (user 2026-12-15: scene < 750 k)");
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

        // World look pass 2026-12-15 (04-art-direction.md "World scale"): the jetties read from the boat — a ladder into the
        // water at the tip (rails above the deck as handles) — and the lighthouse jetty shows the bell the player steers
        // by: an iron bell on a post at the tip, where Sea1 plays SFX_Bell from.
        // World look pass 2026-12-15, plan B2 "signs of life" (Art/blender/jetty_dressing.py): crates, a lobster pot, a
        // rope coil and a float on each jetty, about 2 m or more from the tip where the boat docks, within 1 k triangles a
        // mesh, on the existing pack materials (no new texture).
        [Test]
        public void Radio_PortableSetHasIlluminatedDialMovingKeyAndOriginalContactVolume()
        {
            GameObject root = Open(Radio);
            var body = Find(root, "Cabinet").GetComponent<MeshRenderer>();
            var dial = Find(root, "TuningScale").GetComponent<MeshRenderer>();
            var button = Find(root, "PTT");
            var parts = root.GetComponentsInChildren<MeshFilter>(true);
            Assert.AreEqual(3, parts.Length, "detail shares the existing cabinet, dial and key");
            Assert.LessOrEqual(parts.Sum(p => (int)p.sharedMesh.GetIndexCount(0) / 3), 3000);
            Assert.AreEqual("PortableRadio.fbx", System.IO.Path.GetFileName(
                AssetDatabase.GetAssetPath(body.GetComponent<MeshFilter>().sharedMesh)));
            Assert.That(body.bounds.size.x, Is.InRange(.18f, .20f));
            Assert.That(body.bounds.size.y, Is.InRange(.115f, .118f), "flat cabinet top with no handle or brackets");
            Assert.AreEqual(0f, body.bounds.min.y, .001f);
            Assert.Greater(dial.bounds.center.z, .026f, "dial faces the player");
            Assert.IsTrue(dial.sharedMaterial.IsKeywordEnabled("_EMISSION"));
            Assert.AreEqual(.094f, button.position.x, .001f, "left thumb reaches the raised button");
            Assert.AreEqual(.080f, button.position.y, .001f);
            var box = root.GetComponentsInChildren<BoxCollider>(true).Single();
            Assert.AreEqual(new Vector3(.064f, .0306f, .177f), box.size);
            Assert.Less(Vector3.Distance(new Vector3(0, .0885f, .0008f), box.transform.TransformPoint(box.center)), .00001f);
        }

        // World look pass 2026-12-15 (art review Intro_Crack: stiff folded curtain): the house uses a copy of its mesh in
        // which the curtain's fold edges share one normal per side, so no hard crease is left between its panels.
        [Test]
        public void WoodHouseCurtain_FoldsShadeSoft()
        {
            GameObject root = Open(Quest3ArtBuilder.WoodHousePrefab);
            Transform node = Find(root, "WH_House_LOD0");
            Mesh mesh = node.GetComponent<MeshFilter>().sharedMesh;
            StringAssert.EndsWith("_SoftCloth", mesh.name, "the softened copy, not the FBX mesh");
            int sub = System.Array.FindIndex(node.GetComponent<MeshRenderer>().sharedMaterials, m => m.name == Quest3ArtBuilder.CurtainMaterial);
            Assert.GreaterOrEqual(sub, 0);
            Vector3[] v = mesh.vertices;
            Vector3[] n = mesh.normals;
            var seen = new Dictionary<Vector3Int, List<Vector3>>();
            int curtain = 0, creases = 0;
            foreach (int i in new HashSet<int>(mesh.GetTriangles(sub)))
            {
                if (node.TransformPoint(v[i]).z - root.transform.position.z <= Quest3ArtBuilder.CurtainMinZ)
                {
                    continue;
                }
                curtain++;
                var key = Vector3Int.RoundToInt(v[i] * 1000f);
                if (!seen.TryGetValue(key, out List<Vector3> list))
                {
                    seen[key] = list = new List<Vector3>();
                }
                foreach (Vector3 other in list)
                {
                    // Same face of the sheet (Quest3ArtBuilder.CurtainFront) but a different normal = a hard crease.
                    if (Quest3ArtBuilder.CurtainFront(node, other) == Quest3ArtBuilder.CurtainFront(node, n[i])
                        && Vector3.Dot(other, n[i]) < 0.999f)
                    {
                        creases++;
                    }
                }
                list.Add(n[i]);
            }
            Assert.Greater(curtain, 20, "curtain vertices found");
            Assert.AreEqual(0, creases, "split normals left on the curtain's folds");
        }

        [TestCase("Jetty.prefab", "JettyDressing")]
        [TestCase("Jetty_Home.prefab", "HomeDressing")]
        public void Jetties_CarryFishingGear_AwayFromTheDockingTip(string prefab, string dressing)
        {
            GameObject root = Open(PrefabsDir + prefab);
            foreach ((string part, string mat) in new[] { ("Wood", "LH_Wood"), ("Rope", "WH_Rope"), ("Float", "LH_RedMetal") })
            {
                Transform t = null;
                foreach (Transform c in root.GetComponentsInChildren<Transform>(true))
                {
                    if (c.name == $"{dressing}_{part}_LOD0")
                    {
                        t = c;
                    }
                }
                Assert.IsNotNull(t, $"{dressing}_{part}_LOD0");
                var r = t.GetComponent<MeshRenderer>();
                Assert.AreEqual(mat, r.sharedMaterial.name, part);
                Assert.LessOrEqual(t.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3, 1000, part);
                Vector3 min = root.transform.InverseTransformPoint(r.bounds.min);
                Vector3 max = root.transform.InverseTransformPoint(r.bounds.max);
                Assert.GreaterOrEqual(Mathf.Min(min.z, max.z), 1.9f, $"{part} clear of the docking tip");
            }
        }

        [TestCase("Jetty", "Jetty")]
        [TestCase("Jetty_Home", "JettyHome")]
        public void JettySolidWood_HasAnOutwardTopAndBottomInBothLods(string prefab, string model)
        {
            GameObject root = Open(PrefabsDir + prefab + ".prefab");
            for (int lod = 0; lod < 2; lod++)
            {
                Transform part = Find(root, model + "_LOD" + lod);
                Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                int[] ids = mesh.triangles;
                var toLocal = root.transform.worldToLocalMatrix * part.localToWorldMatrix;
                int top = 0, underside = 0, endGrain = 0;
                for (int i = 0; i < ids.Length; i += 3)
                {
                    Vector3 a = toLocal.MultiplyPoint3x4(v[ids[i]]);
                    Vector3 b = toLocal.MultiplyPoint3x4(v[ids[i + 1]]);
                    Vector3 c = toLocal.MultiplyPoint3x4(v[ids[i + 2]]);
                    Vector3 m = (a + b + c) / 3f;
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    if (m.z > 0.9f && m.z < 2.1f)
                    {
                        if (m.y > 0.548f && m.y < 0.569f && n.y > 0.94f) top++;
                        if (m.y > 0.459f && m.y < 0.480f && n.y < -0.94f) underside++;
                        if (m.y > 0.477f && m.y < 0.545f && n.x * Mathf.Sign(m.x) > 0.92f) endGrain++;
                    }
                }
                Assert.GreaterOrEqual(top, 6, "several distinct top surfaces");
                Assert.GreaterOrEqual(underside, 6, "no back-face hole under the boards");
                Assert.GreaterOrEqual(endGrain, 6, "open ends would still look like paper from the side");
            }
        }

        [Test]
        public void Jetties_HaveATipLadder_TheLighthouseOneAnIronBell()
        {
            foreach (string prefab in new[] { "Jetty.prefab", "Jetty_Home.prefab" })
            {
                GameObject root = Open(PrefabsDir + prefab);
                string lod0 = prefab == "Jetty.prefab" ? "Jetty_LOD0" : "JettyHome_LOD0";
                Bounds b = RenderBounds(root, lod0);
                Assert.Greater(b.max.y, 0.56f + 0.8f, prefab + ": ladder rails / posts stand above the deck");
                Assert.Less(b.min.z, 0f, prefab + ": the ladder hangs off the tip face");
            }
            GameObject jetty = Open(PrefabsDir + "Jetty.prefab");
            Renderer bell = null;
            foreach (Renderer r in jetty.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Jetty_Bell_LOD0")
                {
                    bell = r;
                }
            }
            Assert.IsNotNull(bell, "bell model");
            Assert.AreEqual("LH_Iron", bell.sharedMaterial.name);
            Vector3 c = jetty.transform.InverseTransformPoint(bell.bounds.center);
            Assert.AreEqual(0.45f, c.x, 0.1f, "bell over the deck, opposite the ladder");
            Assert.That(c.y, Is.InRange(2.0f, 2.6f), "bell hangs above head height of a standing adult");
            Assert.Less(c.z, 0.5f, "bell at the tip");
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
                    Assert.IsTrue(System.IO.File.ReadAllBytes(file).SequenceEqual(System.IO.File.ReadAllBytes(inAssets)),
                        $"{pack}/{System.IO.Path.GetFileName(file)}: run the scene builder (Quest3ArtBuilder.ImportOwnArt)");
                    checkedFiles++;
                }
            }
            Assert.GreaterOrEqual(checkedFiles, 40, "weathered textures of the packs + the rowboat albedo");
        }

        // World look pass 2026-12-15 (art-reviewer L1 / Start: big orange blotches on the lamp room walls and floor at arm's
        // length): a kept lamp room is painted and swept, rust only creeps in, dull brown (weather_textures.py RUST).
        // Saturated rust orange stays under 3 % of the wall and floor textures (it was 10-16 %).
        [TestCase("LR_FloorPlate_Albedo.png")]
        [TestCase("LR_IronPaint_Albedo.png")]
        public void LampRoomWallsAndFloor_HaveNoOrangeRustBlotches(string file)
        {
            string path = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, TexturesRoot, "LampRoom", "Textures", file);
            var tex = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(tex.LoadImage(System.IO.File.ReadAllBytes(path)), path);
                Color32[] px = tex.GetPixels32();
                int orange = 0;
                foreach (Color32 c in px)
                {
                    if (c.r > c.g * 1.35f && c.r > c.b * 1.8f && c.r > 64)
                    {
                        orange++;
                    }
                }
                Assert.LessOrEqual(orange / (float)px.Length, 0.03f, file);
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        // World look pass 2026-12-15 (art review Intro_Room: pale "paint splash" chips on the dark wall boards;
        // weather_textures.py damage, wood chips now lift the local colour). Pixels more than 0.12 brighter than their
        // 33 px neighbourhood stay under 0.25 % (they were 0.32 % on the floor, 0.83 % on the furniture).
        // Also the boat's planks (art review S1 "noisy blotches on the bow planks", C item, same chip recipe).
        [TestCase("WoodHouse", "WH_Siding_Albedo.png")]
        [TestCase("WoodHouse", "WH_Floor_Albedo.png")]
        [TestCase("WoodHouse", "WH_Furniture_Albedo.png")]
        [TestCase("RowBoatEdit1", "RB2_Wood_Albedo.png")]
        [TestCase("RowBoatEdit1", "RB2_WoodIn_Albedo.png")]
        public void WoodTextures_HaveNoPaleChipBlotches(string pack, string file)
        {
            string path = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, TexturesRoot, pack, "Textures", file);
            var tex = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(tex.LoadImage(System.IO.File.ReadAllBytes(path)), path);
                int w = tex.width, h = tex.height;
                Color32[] px = tex.GetPixels32();
                var lum = new float[w * h];
                for (int i = 0; i < px.Length; i++)
                {
                    lum[i] = (0.2126f * px[i].r + 0.7152f * px[i].g + 0.0722f * px[i].b) / 255f;
                }
                // Integral image; the border (one box radius) is left out.
                const int r = 16;
                var sum = new double[(w + 1) * (h + 1)];
                for (int y = 0; y < h; y++)
                {
                    double row = 0;
                    for (int x = 0; x < w; x++)
                    {
                        row += lum[y * w + x];
                        sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + row;
                    }
                }
                int bright = 0;
                for (int y = r; y < h - r; y++)
                {
                    for (int x = r; x < w - r; x++)
                    {
                        int x0 = x - r, x1 = x + r + 1, y0 = y - r, y1 = y + r + 1;
                        double box = sum[y1 * (w + 1) + x1] - sum[y0 * (w + 1) + x1] - sum[y1 * (w + 1) + x0] + sum[y0 * (w + 1) + x0];
                        if (lum[y * w + x] - box / ((2 * r + 1) * (2 * r + 1)) > 0.12f)
                        {
                            bright++;
                        }
                    }
                }
                Assert.LessOrEqual(bright / (float)((w - 2 * r) * (h - 2 * r)), 0.0025f, file);
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        // World look pass 2026-12-15 (art-reviewer S2: saturated toy-red tower stripes against the cool sunset;
        // weather_textures.py FADE): the painted bands are faded by sun and salt. Mean HSV saturation was 0.58 / 0.71.
        [TestCase("LH_BrickRed_Albedo.png", 0.45f)]
        [TestCase("LH_RedMetal_Albedo.png", 0.62f)]
        public void LighthouseRedBands_AreFaded(string file, float maxSaturation)
        {
            string path = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, TexturesRoot, "LightHouse", "Textures", file);
            var tex = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(tex.LoadImage(System.IO.File.ReadAllBytes(path)), path);
                double sum = 0;
                Color32[] px = tex.GetPixels32();
                foreach (Color32 c in px)
                {
                    int max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    int min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    sum += max > 0 ? (max - min) / (double)max : 0.0;
                }
                Assert.LessOrEqual(sum / px.Length, maxSaturation, file);
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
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
        public void LensGlassMaterial_HasFilteredWearAndPolishedPrisms()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LensGlass);
            Assert.IsNotNull(mat);
            Assert.AreEqual("MyVrGame/LampRoomPrism", mat.shader.name);
            Assert.GreaterOrEqual(mat.renderQueue, (int)UnityEngine.Rendering.RenderQueue.AlphaTest);
            Assert.GreaterOrEqual(mat.GetFloat("_Smoothness"), .98f);
            Assert.That(mat.GetColor("_BaseColor").a, Is.InRange(.80f, .88f));
            Assert.Less(mat.GetColor("_BaseColor").grayscale, .6f);
            var tint = mat.GetColor("_BaseColor");
            Assert.Greater(tint.g, tint.r);
            Assert.Greater(tint.b, tint.r);
            var mask = (Texture2D)mat.GetTexture("_Wear");
            Assert.IsNotNull(mask);
            Assert.AreEqual(TextureFormat.R8, mask.format);
            Assert.Greater(mask.mipmapCount, 1);
            var pixels = mask.GetPixels32();
            int marks = System.Array.FindAll(pixels, p => p.r > 40).Length;
            Assert.That(marks, Is.InRange(pixels.Length / 250, pixels.Length / 8));
        }

        // World look pass 2026-12-15 (04-art-direction.md palette; art-reviewer L1: the lens read as mint plastic): the
        // opaque lens glass is a dark, grey-green base with a strong metallic reflection, never a pale saturated mint.
        [TestCase("Assets/_Game/Art/Materials/Quest3/FresnelLens/FL_Glass.mat")]
        public void LensGlass_IsDarkGreyGreen_Reflective(string path)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsNotNull(mat, path);
            Color c = mat.GetColor("_BaseColor");
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            Assert.LessOrEqual(max, 0.42f, "dark base: the reflection carries the glass");
            Assert.LessOrEqual((max - min) / max, 0.3f, "grey-green, not saturated mint");
            Assert.GreaterOrEqual(mat.GetFloat("_Metallic"), 0.6f);
            Assert.GreaterOrEqual(mat.GetFloat("_Smoothness"), 0.95f);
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
                bool closeUp = path.Contains("/RowBoatEdit1/") || path.Contains("/Hands/") || path.Contains("/PortableRadio/");
                Assert.IsTrue(ti.mipmapEnabled, path);
                Assert.AreEqual(normal || closeUp ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6, a.format, path);
                Assert.AreEqual(normal ? TextureImporterType.NormalMap : TextureImporterType.Default, ti.textureType, path);
                Assert.LessOrEqual(a.maxTextureSize, 2048, path);
                count++;
            }
            // 66 (RowBoat, Radio, LightHouse, LampRoom, MusicBox; lamp room v3: LR_Cloth out, LR_TableWood in, still 9 sets) + WoodHouse 42 + Ship1 30 + FloorCrack 3 (FC_RawWood;
            // its WH_Floor copy is not imported, WoodHouse's is reused) + second delivery 45 (Hands 3, OilLantern 6,
            // Matchstick 6, Matchbox 3, Mirror 12, Rock1 3, RowBoatEdit1 12) + own RepairTable 3 (RT_Wood, baked by
            // Art/blender/repair_table.py, 2026-12-12) + own SeaRocks 3 (SR_Rock, baked by Art/blender/sea_rocks.py v2,
            // world look pass 2026-12-15).
            // Plus three original maps for the portable radio.
            Assert.AreEqual(195, count, "Albedo + Normal + MetallicSmoothness per material set");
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

        [TestCase("Jetty", "JettyStructural")]
        [TestCase("Jetty_Home", "HomeJettyStructural")]
        public void JettyJoinery_TiesTheDeckToThePiles_WithoutNewColliders(string prefab, string model)
        {
            GameObject root = Open(PrefabsDir + prefab + ".prefab");
            Transform joinery = Find(root, model);
            Assert.IsNotNull(joinery);
            Assert.IsNull(joinery.GetComponentInChildren<Collider>());
            LOD[] lods = joinery.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(2, lods.Length);
            MeshRenderer wood = lods[0].renderers[0] as MeshRenderer;
            Assert.IsNotNull(wood);
            Assert.That(wood.bounds.max.y, Is.InRange(0.44f, 0.51f), "meets the existing stringers under the deck");
            Assert.Less(wood.bounds.min.y, -0.31f, "supports are embedded in the piles below water");
            Assert.AreEqual(6, root.GetComponentsInChildren<CapsuleCollider>().Length);
        }

        [Test]
        public void FurnitureBracing_DoesNotMoveTheDeskOrThePuzzleTableTops()
        {
            GameObject root = Open(WoodHouse);
            Transform brace = Find(root, "DeskCrossbar");
            Assert.IsNotNull(brace);
            Renderer renderer = brace.GetComponentInChildren<Renderer>();
            Bounds r = renderer.bounds;
            Assert.AreEqual(-1.962f, r.center.x, 0.035f, "inside the two western desk legs");
            Assert.AreEqual(2.085f, r.center.y, 0.015f);
            Assert.AreEqual(-1.905f, r.center.z, 0.035f, "bridge the legs front to back");
            Assert.AreEqual(0.425f, r.size.z, 0.015f);
            Assert.IsNull(brace.GetComponentInChildren<Collider>(), "do not change navigation or hand constraints");
            LOD[] lods = Find(root, "WH_House").GetComponent<LODGroup>().GetLODs();
            CollectionAssert.Contains(lods[0].renderers, renderer);
            CollectionAssert.DoesNotContain(lods[1].renderers, renderer);

            GameObject table = Open(Quest3ArtBuilder.RepairTablePrefab);
            Bounds t = table.GetComponentInChildren<Renderer>().bounds;
            Assert.AreEqual(0.74f, t.max.y, 0.003f, "puzzle pieces stay on the same surface");
            Assert.AreEqual(0f, t.min.y, 0.003f);
            Assert.AreEqual(0.72f, table.GetComponent<BoxCollider>().center.y, 0.001f);
        }

        [Test]
        public void PlayerPov_TwoArticulatedHandsWithOpaqueCuffsAndNoArms()
        {
            GameObject rig = Open("Assets/_Game/Prefabs/XRRig.prefab");
            Assert.IsNull(rig.transform.Find("Forearm_L"));
            Assert.IsNull(rig.transform.Find("Forearm_R"));
            Assert.IsNotNull(rig.GetComponent<MyVrGame.Controls.PlayerWristHands>());
            int replacements = 0;
            foreach (Transform node in rig.GetComponentsInChildren<Transform>(true))
            {
                if (!node.name.StartsWith("WristOnly_",System.StringComparison.Ordinal)) continue;
                replacements++;
                Assert.IsNotNull(node.GetComponent<Animator>(), "Player pose sampling requires a root Animator");
                var skin = node.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Assert.IsNotNull(skin);
                Assert.That(skin.bones.Length,Is.GreaterThanOrEqualTo(17),"complete articulated fingers");
                Assert.AreEqual("MyVrGame/WristFade", skin.sharedMaterials[1].shader.name);
                var cuff = skin.sharedMaterials[1];
                Assert.AreEqual("Opaque", cuff.GetTag("RenderType", false));
                Assert.Less(cuff.renderQueue, 2440, "draw before the boat's depth mask");
                string shader = System.IO.File.ReadAllText(AssetDatabase.GetAssetPath(cuff.shader));
                StringAssert.DoesNotContain("AlphaToMask", shader);
                StringAssert.DoesNotContain("clip(", shader);
                var baked = new Mesh();
                try
                {
                    skin.BakeMesh(baked);
                    var uv = baked.uv;
                    float min = 1f, max = 0f;
                    foreach (int i in baked.GetIndices(1))
                    {
                        min = Mathf.Min(min, uv[i].y);
                        max = Mathf.Max(max, uv[i].y);
                    }
                    Assert.Less(min, .01f);
                    Assert.Greater(max, .99f);
                    float behindWrist = 1f;
                    foreach (Vector3 vertex in baked.vertices)
                    {
                        Vector3 world = skin.transform.TransformPoint(vertex);
                        behindWrist = Mathf.Min(behindWrist,node.InverseTransformPoint(world).z);
                    }
                    Assert.Greater(behindWrist,-.015f,"skin is cut at wrist, not sleeve/forearm");
                }
                finally
                {
                    Object.DestroyImmediate(baked);
                }
            }
            Assert.AreEqual(2,replacements);
            GameObject boat = Open(BoatBuilder.PrefabPath);
            Assert.IsNull(boat.GetComponentInChildren<MyVrGame.Boat.BoatSeat>().transform.Find("BoatPovLegs"));
        }

        [Test]
        public void BowLantern_ClearsSightLineAndBothOarsAtFullStroke()
        {
            GameObject rig = Open(BoatBuilder.PrefabPath);
            var post = rig.transform.Find("Boat/LanternPost");
            Assert.IsNotNull(post);
            Assert.IsEmpty(post.GetComponentsInChildren<Light>(true));
            Assert.IsEmpty(post.GetComponentsInChildren<Collider>(true));
            Assert.IsEmpty(post.GetComponentsInChildren<Rigidbody>(true));
            var flame = post.GetComponentsInChildren<Renderer>().Single(r => r.name == "LN_Flame_Mesh");
            Assert.AreEqual("MyVrGame/LanternFlame", flame.sharedMaterial.shader.name);
            Assert.AreEqual(.03f, flame.GetComponent<MeshFilter>().sharedMesh.bounds.size.z, .001f);
            Assert.AreEqual(60f, post.Find("Bail/OilLantern").localEulerAngles.y, .01f);
            Assert.AreEqual(128, flame.sharedMaterial.GetTexture("_BaseMap").width);
            var bounds = new Bounds(post.position, Vector3.zero);
            foreach (Renderer r in post.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
            Assert.Greater(bounds.min.y, .56f, "clear the .54 m bow deck even during sway");
            bounds.Expand(.04f); // 20 mm swing of the 217 mm lamp at 5 degrees.
            Assert.Less(bounds.max.y, rig.GetComponentInChildren<MyVrGame.Boat.BoatSeat>().EyeHeightAboveWater);
            var tuning = AssetDatabase.LoadAssetAtPath<MyVrGame.Rowing.OarTuning>(BoatBuilder.OarTuningPath);
            foreach (float side in new[] { -1f, 1f })
            {
                var oar = tuning.Geometry(side);
                float closest = float.MaxValue;
                for (int i = 0; i <= 60; ++i)
                for (int j = 0; j <= 24; ++j)
                {
                    Vector3 shaft = MyVrGame.Rowing.OarMath.Rotation(side,
                        Mathf.Lerp(oar.SweepMin, oar.SweepMax, i / 60f),
                        Mathf.Lerp(oar.LiftMin, oar.LiftMax, j / 24f)) * Vector3.up;
                    for (float t = -oar.Outboard; t <= oar.Inboard + .08f; t += .02f)
                        closest = Mathf.Min(closest, bounds.SqrDistance(oar.Pin + shaft * t));
                }
                // Include the full blade half-width and the spatial gap between samples.
                Assert.Greater(Mathf.Sqrt(closest), .5f * oar.BladeWidth + .08f);
            }
        }

        [Test]
        public void PlayerOars_AreSolidArtAtTheirUnchangedPhysicalPins()
        {
            GameObject boat = Open(BoatBuilder.PrefabPath);
            int count = 0;
            foreach (var oar in boat.GetComponentsInChildren<MyVrGame.Rowing.OarBody>(true))
            {
                count++;
                Transform mount = oar.transform.Find("PlayerOarArt");
                Assert.IsNotNull(mount);
                Assert.AreEqual(Vector3.zero,mount.localPosition);
                Assert.AreEqual(Quaternion.identity,mount.localRotation);
                Assert.IsEmpty(mount.GetComponentsInChildren<Collider>());
                Assert.AreEqual(2,mount.GetComponentsInChildren<MeshRenderer>().Length);
                Bounds stock = mount.Find(PlayerRowingVisualBuilder.AshName).GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.AreEqual(-oar.Tuning.Outboard,stock.min.y,.002f);
                Assert.AreEqual(oar.Tuning.HandleEnd,stock.max.y,.002f);
                Assert.AreEqual(oar.Tuning.BladeWidth,stock.size.x,.003f);
                Assert.Greater(stock.size.z,.035f,"rounded shaft and real thin spoon blade, not a plane");
            }
            Assert.AreEqual(2,count);
            foreach (Transform t in boat.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "RB2_Oar_L" || t.name == "RB2_Oar_R") Assert.IsFalse(t.gameObject.activeInHierarchy);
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
