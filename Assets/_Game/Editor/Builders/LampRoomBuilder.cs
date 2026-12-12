using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Flow;
using MyVrGame.Puzzle;
using MyVrGame.Radio;
using MyVrGame.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds the <c>LampRoom</c> scene (03-content.md §3–5): the widened lamp room (LampRoom_Wide.fbx, interior radius 3 m,
    /// unpacked), the player standing at <see cref="LampRoomLayout.Stand"/> facing the lamp and free to walk (the seat has
    /// <c>startOnFoot</c>), the 7-step puzzle props at the standing-height positions of <see cref="LampRoomLayout"/>
    /// (greybox supports for the mirror and the ring tray), the music box on the room's desk, the radio,
    /// cold → warm lights, the beam, a sea plane below the windows with Ship1 for the ending, and the title card.
    /// Everything the player sees is under <c>Present</c> (hidden during the memory overlay). Idempotent.
    /// </summary>
    public static partial class LampRoomBuilder
    {
        public static readonly string ScenePath = SceneBuilder.ScenesDir + "/" + ChapterScenes.LampRoom + ".uni" + "ty";
        public const string MaterialsDir = SceneBuilder.CodeRoot + "/Art/Materials/Chapter1";
        public const string KeepsakeName = "Keepsake_MusicBox";

        // The old seated layout (vendor room, stool 1.15 m from the lens). The lamp room no longer uses it; the 360° scenes
        // (Video360Builder) still take their viewpoint and eye height from these.
        public static readonly Vector3 Seat = new Vector3(0f, 0f, 1.15f);
        public const float SeatYaw = 180f;
        /// <summary>Seated eye height of the 360° scenes, m (15-video-360.md camera height 1.2 m).</summary>
        public const float EyeHeight = 1.2f;
        /// <summary>Sea level below the lamp room (the tower), m.</summary>
        public const float SeaY = -18f;

        // Positions: LampRoomLayout (03-content.md §3 layout table). The tray holds the 3 loose lens panels side by side
        // (each up to 0.37 m long, 0.124 m wide): 0.52 × 0.42 m.

        /// <summary>Yaw of the repair table (its front, local +Z, faces the lens); its props are placed in this frame.</summary>
        private static float TableYaw => LampRoomLayout.YawTowardAxis(LampRoomLayout.RepairTable);

        /// <summary>Offset in the repair table's frame (x right, z toward the lens) to the world.</summary>
        private static Vector3 TableDir(Vector3 v) => Quaternion.Euler(0f, TableYaw, 0f) * v;

        private static readonly Color LampYellow = new Color32(0xF4, 0xC6, 0x6B, 0xFF);
        private static readonly Color Amber = new Color32(0xB8, 0x79, 0x36, 0xFF);
        private static readonly Color DeepSea = new Color32(0x03, 0x21, 0x41, 0xFF);
        private static readonly Color Wood = new Color32(0x6B, 0x4A, 0x2F, 0xFF);

        public static void Build(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var present = new GameObject("Present");
            var logic = new GameObject("Logic");

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(present.transform, false);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            TimeOfDayBuilder.Install(sun, TimeOfDayBuilder.Afternoon, log);

            GameObject room = PlaceRoom(present.transform, log);
            Transform roomT = room.transform;
            Transform lensPivot = FindDeep(roomT, "Lens_Pivot");
            Transform beacon = FindDeep(roomT, "Beacon");
            Hide(roomT, "Prop_Matchbox");
            // The vendor lens (overlapping glass bands) and its spare lenses give way to PuzzleLens (Art/blender/puzzle_lens.py).
            foreach (string vendor in new[] { "Lens_Glass", "Lens_Frame", "Prop_SpareLens_L", "Prop_SpareLens_M", "Prop_SpareLens_S" })
            {
                Hide(roomT, vendor);
            }
            // The room prefab carries a music box on MusicBox_Socket, 1.8 m from the eye: out of the 0.7 m seated reach
            // (03-content.md §3). The keepsake is placed at the layout's spot instead; the socket copy is hidden.
            Hide(roomT, "MusicBox");

            // Start point (the BoatSeat registers in the seat anchor; startOnFoot makes the shore controller stand the player
            // here, facing the lens, and let the left stick walk them round the room: 02-gameplay.md §5 and 4b).
            // The seat stays outside Present: the rig keeps following the body while the memory overlay hides the room.
            var seat = new GameObject("Seat");
            seat.transform.SetPositionAndRotation(LampRoomLayout.Stand, Quaternion.Euler(0f, LampRoomLayout.StandYaw, 0f));
            BoatSeat boatSeat = seat.AddComponent<BoatSeat>();
            BuilderUtil.SetRef(boatSeat, "anchor", ChapterAssetsBuilder.Load<BoatSeatAnchor>(RigBuilder.SeatAnchorPath));
            BuilderUtil.SetRef(boatSeat, "boat", seat.transform);
            var seatSo = new SerializedObject(boatSeat);
            seatSo.FindProperty("waterLevel").floatValue = 0f;
            seatSo.FindProperty("eyeHeightAboveWater").floatValue = LampRoomLayout.EyeHeight;
            seatSo.FindProperty("startOnFoot").boolValue = true;
            seatSo.ApplyModifiedPropertiesWithoutUndo();
            // Fallback head point (reach is measured from the tracked head; this is used when none is tracked).
            var eye = new GameObject("SeatEye");
            eye.transform.SetParent(seat.transform, false);
            eye.transform.localPosition = new Vector3(0f, LampRoomLayout.EyeHeight, 0f);

            PuzzleTuning tuning = ChapterAssetsBuilder.Load<PuzzleTuning>(ChapterAssetsBuilder.PuzzleTuningPath);
            var gatewayAnchor = ChapterAssetsBuilder.Load<InputGatewayAnchor>(RigBuilder.InputAnchorPath);
            var haptics = ChapterAssetsBuilder.Load<HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested"));

            // Lens frame on a yaw root at the pivot: the beam is the root's forward; it starts at the wall (−X, the
            // player's right) and has to be turned 90° to the sea (−Z, behind the lamp).
            var lensYaw = new GameObject("LensYaw");
            lensYaw.transform.SetParent(present.transform, false);
            lensYaw.transform.SetPositionAndRotation(lensPivot.position, Quaternion.LookRotation(Vector3.left));
            lensPivot.SetParent(lensYaw.transform, true);
            Grabbable lensGrab = lensYaw.AddComponent<Grabbable>();
            SetGrab(lensGrab, GrabMode.Yaw, GrabButton.Grip, Handle(lensYaw.transform, "LensHandle", new Vector3(0f, 1.0f, 0.75f)));
            var sea = new GameObject("SeaDirection");
            sea.transform.SetParent(present.transform, false);
            sea.transform.SetPositionAndRotation(lensPivot.position, Quaternion.LookRotation(Vector3.back));

            Vector3 wickPos = beacon != null ? beacon.position : lensPivot.position + Vector3.up;
            var wick = new GameObject("Wick");
            wick.transform.SetParent(lensYaw.transform, false);
            wick.transform.position = wickPos;
            Material wickMat = Lit("M_Wick", new Color(0.12f, 0.1f, 0.08f), 0.8f);
            Prim(PrimitiveType.Cylinder, wick.transform, "WickMesh", Vector3.zero, new Vector3(0.02f, 0.03f, 0.02f), wickMat, false);
            GameObject flame = Prim(PrimitiveType.Sphere, wick.transform, "Flame", new Vector3(0f, 0.05f, 0f),
                new Vector3(0.04f, 0.08f, 0.04f), Unlit("M_Flame", LampYellow), false);
            Light lamp = AddLight(wick.transform, "LampLight", LightType.Point, Amber, 2.5f, 6f);

            // The big lens is PuzzleLens: every glass panel is its own object between brass ribs (02-gameplay.md §5, user
            // 2026-12-12). At load the puzzle takes 3 random panels out (LensPanelPicker) and shows their meshes on the 3
            // loose panels here; the player seats each back in its own socket. The lens sits under the yaw root, so the
            // panels turn with the frame in step 7.
            PlaceLens(lensYaw.transform, lensPivot, log, out Transform[] sockets, out Transform[] socketGlass);
            Vector3 trayPos = LampRoomLayout.RingTray;
            var tray = Box(present.transform, "RingTray", trayPos, new Vector3(0.52f, 0.03f, 0.42f), Wood, true);
            Pillar(present.transform, "RingTrayLeg", trayPos, Wood);
            Material panelGlass = ChapterAssetsBuilder.Load<Material>(Quest3ArtBuilder.LensGlassMaterial);
            Material ghostMaterial = Transparent("M_RingGhost", new Color(0.55f, 0.8f, 1f, 0.25f));
            var rings = new Grabbable[3];
            var trayHomes = new Transform[3];
            var ghosts = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                // Side by side across the tray (player's x), lying with the outward face up and the long side along the
                // tray's depth; resting about 5 cm above the tray's centre (the panel's centre is 3.5 cm over its ends).
                Vector3 home = trayPos + PlayerDir(new Vector3((i - 1) * 0.17f, 0.05f, 0f));
                Quaternion flat = Quaternion.LookRotation(Vector3.up, PlayerDir(Vector3.right));
                rings[i] = LoosePanel(present.transform, i, panelGlass, home, flat, out trayHomes[i]);
                ghosts[i] = PanelGhost(present.transform, i, ghostMaterial);
            }

            // Repair table with the matchbox (tray slides along the box) and the radio.
            Vector3 tableTop = LampRoomLayout.RepairTable;
            // Old chipped wooden table (Quest3ArtBuilder.RepairTablePrefab, user request 2026-12-12): same 0.6 × 0.04 ×
            // 0.5 m top centred on tableTop (top surface 0.74 m) with its BoxCollider; origin on the floor below.
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Quest3ArtBuilder.RepairTablePrefab);
            if (tablePrefab == null)
            {
                throw new System.InvalidOperationException($"Missing {Quest3ArtBuilder.RepairTablePrefab} (run Quest3ArtBuilder first).");
            }
            var table = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab);
            table.name = "RepairTable";
            table.transform.SetParent(present.transform, false);
            table.transform.SetPositionAndRotation(new Vector3(tableTop.x, tableTop.y - 0.72f, tableTop.z), Quaternion.Euler(0f, TableYaw, 0f));
            // Real matchbox size (Matchbox_Quest3: 36.5 × 15.5 × 52 mm, the tray slides along the box's +Z).
            GameObject matchbox = Box(present.transform, "Matchbox", tableTop + TableDir(new Vector3(0.1f, 0f, 0.12f)) + Vector3.up * (0.02f + MatchboxSize.y * 0.5f),
                MatchboxSize, new Color32(0x9C, 0x3B, 0x2A, 0xFF), false);
            matchbox.transform.rotation = Quaternion.Euler(0f, TableYaw + 90f, 0f);
            var trayGo = Box(matchbox.transform, "Tray", Vector3.zero, Vector3.one, new Color32(0xD8, 0xC8, 0xA0, 0xFF), false);
            trayGo.transform.localScale = new Vector3(0.9f, 0.8f, 0.95f);
            Grabbable trayGrab = trayGo.AddComponent<Grabbable>();
            SetGrab(trayGrab, GrabMode.Slide, GrabButton.Trigger, null, tuning.trayTravel);
            var striker = new GameObject("Striker");
            striker.transform.SetParent(matchbox.transform, false);
            striker.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            striker.transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            GameObject match = Prim(PrimitiveType.Cube, present.transform, "Match", matchbox.transform.position + Vector3.up * (MatchboxSize.y * 0.5f + 0.003f),
                new Vector3(0.004f, 0.004f, 0.05f), Lit("M_MatchWood", new Color32(0xE0, 0xC8, 0x90, 0xFF), 0.8f), false);
            match.transform.rotation = matchbox.transform.rotation;
            var head = Prim(PrimitiveType.Sphere, match.transform, "Head", new Vector3(0f, 0f, 0.55f), new Vector3(1.6f, 1.6f, 0.15f),
                Lit("M_MatchHead", new Color32(0x8A, 0x20, 0x1A, 0xFF), 0.7f), false);
            Grabbable matchGrab = match.AddComponent<Grabbable>();
            SetGrab(matchGrab, GrabMode.Free, GrabButton.Either, null); // Grip or Trigger (user 2026-12-12)
            GameObject sparks = Prim(PrimitiveType.Sphere, head.transform, "Sparks", Vector3.zero, Vector3.one * 3f, Unlit("M_Spark", LampYellow), false);
            Grabbable boxGrab = matchbox.AddComponent<Grabbable>();
            SetGrab(boxGrab, GrabMode.Free, GrabButton.Grip, null);
            DressMatchbox(matchbox, trayGo);
            DressMatch(match, head);
            GameObject radio = PlaceRadio(present.transform, tableTop + TableDir(new Vector3(-0.15f, 0f, -0.1f)) + Vector3.up * 0.02f, log);

            // Mirror on its swivel stand in the west window's beam (the sun comes in from −X, 20° up, through the pane at 180°).
            Vector3 mirrorPos = LampRoomLayout.MirrorStand;
            Pillar(present.transform, "MirrorStand", mirrorPos - Vector3.up * MirrorCentreAboveBase, Wood);
            Box(present.transform, "MirrorStandTop", mirrorPos - Vector3.up * (MirrorCentreAboveBase + 0.015f), new Vector3(0.32f, 0.03f, 0.32f), Wood, false);
            var mirror = new GameObject("Mirror");
            mirror.transform.SetParent(present.transform, false);
            mirror.transform.SetPositionAndRotation(mirrorPos, Quaternion.LookRotation(new Vector3(-mirrorPos.x, 0f, -mirrorPos.z))); // faces the room
            Prim(PrimitiveType.Cylinder, mirror.transform, "Glass", Vector3.zero, new Vector3(0.25f, 0.005f, 0.25f),
                Lit("M_MirrorGlass", new Color(0.85f, 0.9f, 0.95f), 0.05f, 1f), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            DressMirror(present.transform, mirror.transform);
            Grabbable mirrorGrab = mirror.AddComponent<Grabbable>();
            SetGrab(mirrorGrab, GrabMode.Swivel, GrabButton.Grip, null); // any part of the mirror (user 2026-12-12: the edge point was missed)
            GameObject spot = Prim(PrimitiveType.Quad, present.transform, "LightSpot", Vector3.zero, Vector3.one * 0.06f,
                Unlit("M_LightSpot", new Color(1f, 0.92f, 0.7f)), false);

            // Music box on the room's desk under the window at −17°, dark until the light comes on.
            Vector3 musicBoxPos = LampRoomLayout.MusicBox;
            GameObject boxVisual = PlaceMusicBox(present.transform, musicBoxPos, out Grabbable musicBox,
                out Grabbable key, out Transform lid);
            Light reveal = AddLight(present.transform, "MusicBoxReveal", LightType.Point, LampYellow, 1.2f, 1.2f);
            reveal.transform.position = musicBoxPos + Vector3.up * 0.4f;

            // Decoration on the repair table: the keeper's logbook (red herring) and the oil can, both grabbable.
            BuildDecor(present.transform, logic.transform, roomT, eye.transform, tuning, gatewayAnchor, haptics, log,
                out Grabbable logbookGrab, out LogbookController logbookCtl, out Grabbable oilCanGrab);

            // Room lights: cold fill that warms up; the beam on the lens frame.
            Light fill = AddLight(present.transform, "Fill", LightType.Point, new Color32(0x80, 0x7C, 0xA8, 0xFF), 0.6f, 6f);
            fill.transform.position = new Vector3(0f, 2.8f, 0.6f);
            var beam = new GameObject("Beam");
            beam.transform.SetParent(lensYaw.transform, false);
            beam.transform.position = wickPos;
            Light beamLight = AddLight(beam.transform, "BeamLight", LightType.Spot, LampYellow, 8f, 80f);
            beamLight.spotAngle = 12f;
            var cone = new GameObject("BeamCone");
            cone.transform.SetParent(beam.transform, false);
            cone.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            var coneR = cone.AddComponent<MeshRenderer>();
            coneR.sharedMaterial = Transparent("M_BeamCone", new Color(LampYellow.r, LampYellow.g, LampYellow.b, 0.12f));
            coneR.shadowCastingMode = ShadowCastingMode.Off;

            // The sea below and the ending's ship on its way to the reef, 150 m out toward the sea window.
            GameObject seaPlane = Prim(PrimitiveType.Plane, present.transform, "Sea", new Vector3(0f, SeaY, -150f),
                new Vector3(60f, 1f, 60f), Lit("M_SeaPlaceholder", DeepSea, 0.15f), false);
            GameObject ship = PlaceShip(present.transform, log);

            // Title card (placeholder emblem; the title text needs the string tables, 06-ui-ux.md).
            // On the far side of the lens, 25° right of the first view, so the player standing at the start sees it past the lens.
            Vector3 standEye = LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight;
            GameObject title = Prim(PrimitiveType.Quad, present.transform, "TitleCard", new Vector3(-1.7f, 1.75f, -1.9f),
                new Vector3(0.8f, 0.4f, 1f), Unlit("M_TitleCard", LampYellow), false);
            title.transform.rotation = Quaternion.LookRotation(title.transform.position - standEye);

            // Logic (outside Present so the tune and directors keep running during the memory overlay).
            AudioSource sfx = ChapterAssetsBuilder.Source(logic.transform, "PuzzleSfx", null, true, minDistance: 1f, maxDistance: 8f, volume: 0.7f);
            sfx.transform.position = new Vector3(0f, 1f, 0.75f);
            AudioSource music = ChapterAssetsBuilder.Source(logic.transform, "LightMusic", ChapterAssetsBuilder.Clip("Music_LightOn"), false);
            AudioSource burst = ChapterAssetsBuilder.Source(logic.transform, "FlameBurst", ChapterAssetsBuilder.Clip("SFX_FlameBurst"), true);
            burst.transform.position = wickPos;
            AudioSource tune = ChapterAssetsBuilder.Source(logic.transform, "MusicBoxTune", ChapterAssetsBuilder.Clip("Music_MusicBox"), false);
            AudioSource horn = ChapterAssetsBuilder.Source(ship.transform, "Horn", ChapterAssetsBuilder.Clip("SFX_Horn"), true, minDistance: 40f, maxDistance: 400f, volume: 0.5f);
            AudioSource endMusic = ChapterAssetsBuilder.Source(logic.transform, "EndingMusic", ChapterAssetsBuilder.Clip("Music_Ending"), false);
            // The draught through the door gaps (scenes 4–8, sheet O8 wind row) with the sea far below.
            AudioSource wind = ChapterAssetsBuilder.Source(logic.transform, "Ambience", ChapterAssetsBuilder.Clip("SFX_WindLoop"), false, true, true, volume: 0.15f);
            ChapterAssetsBuilder.Source(logic.transform, "SeaBelow", ChapterAssetsBuilder.Clip("SFX_WavesLoop"), false, true, true, volume: 0.15f);

            var grabberGo = new GameObject("HandGrabber");
            grabberGo.transform.SetParent(logic.transform, false);
            HandGrabber grabber = grabberGo.AddComponent<HandGrabber>();
            BuilderUtil.SetRef(grabber, "gatewayAnchor", gatewayAnchor);
            BuilderUtil.SetRef(grabber, "hapticRequested", haptics);
            BuilderUtil.SetRef(grabber, "tuning", tuning);
            SetArray(grabber, "grabbables", new Object[] { trayGrab, matchGrab, boxGrab, mirrorGrab, rings[0], rings[1], rings[2], lensGrab, musicBox, key, logbookGrab, oilCanGrab });
            // Held loose objects stop at the same surfaces as the drawn hands (tables, walls; user 2026-12-12).
            var grabberSo = new SerializedObject(grabber);
            grabberSo.FindProperty("surfaces").intValue = 1 << FurnitureColliders.EnsureLayer();
            grabberSo.ApplyModifiedPropertiesWithoutUndo();
            BuilderUtil.SetRef(logbookCtl, "grabber", grabber);

            var puzzleGo = new GameObject("LampPuzzle");
            puzzleGo.transform.SetParent(logic.transform, false);
            LampPuzzleController puzzle = puzzleGo.AddComponent<LampPuzzleController>();
            BuilderUtil.SetRef(puzzle, "tuning", tuning);
            BuilderUtil.SetRef(puzzle, "gatewayAnchor", gatewayAnchor);
            BuilderUtil.SetRef(puzzle, "hapticRequested", haptics);
            BuilderUtil.SetRef(puzzle, "puzzleStepChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.PuzzleStepChanged));
            BuilderUtil.SetRef(puzzle, "lightIsLit", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.LightIsLit));
            BuilderUtil.SetRef(puzzle, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(puzzle, "hintContextChanged", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.HintContextChanged));
            BuilderUtil.SetRef(puzzle, "seatEye", eye.transform);
            BuilderUtil.SetRef(puzzle, "table", matchbox.transform);
            BuilderUtil.SetRef(puzzle, "tray", trayGrab);
            BuilderUtil.SetRef(puzzle, "match", matchGrab);
            BuilderUtil.SetRef(puzzle, "matchHead", head.transform);
            BuilderUtil.SetRef(puzzle, "striker", striker.transform);
            BuilderUtil.SetRef(puzzle, "sparks", sparks);
            BuilderUtil.SetRef(puzzle, "mirror", mirrorGrab);
            BuilderUtil.SetRef(puzzle, "mirrorFace", mirror.transform);
            BuilderUtil.SetRef(puzzle, "sun", sun.transform);
            BuilderUtil.SetRef(puzzle, "wick", wick.transform);
            BuilderUtil.SetRef(puzzle, "lightSpot", spot.transform);
            BuilderUtil.SetRef(puzzle, "flame", flame);
            SetArray(puzzle, "rings", rings);
            SetArray(puzzle, "trayHomes", trayHomes);
            SetArray(puzzle, "sockets", sockets);
            SetArray(puzzle, "socketGlass", socketGlass);
            SetArray(puzzle, "ringGhosts", ghosts);
            BuilderUtil.SetRef(puzzle, "lensFrame", lensGrab);
            BuilderUtil.SetRef(puzzle, "sea", sea.transform);
            BuilderUtil.SetRef(puzzle, "sfx", sfx);
            BuilderUtil.SetRef(puzzle, "traySlide", ChapterAssetsBuilder.Clip("SFX_TraySlide"));
            BuilderUtil.SetRef(puzzle, "scrape", ChapterAssetsBuilder.Clip("SFX_MatchScrape"));
            BuilderUtil.SetRef(puzzle, "crackle", ChapterAssetsBuilder.Clip("SFX_WickCrackle"));
            BuilderUtil.SetRef(puzzle, "clack", ChapterAssetsBuilder.Clip("SFX_RingClack"));
            BuilderUtil.SetRef(puzzle, "lensTurn", ChapterAssetsBuilder.Clip("SFX_LensTurn"));
            SetArray(puzzle, "returnables", new Object[] { matchGrab, boxGrab, rings[0], rings[1], rings[2] });

            var lightingGo = new GameObject("LampRoomLighting");
            lightingGo.transform.SetParent(logic.transform, false);
            LampRoomLighting lighting = lightingGo.AddComponent<LampRoomLighting>();
            BuilderUtil.SetRef(lighting, "lightIsLit", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.LightIsLit));
            BuilderUtil.SetRef(lighting, "fill", fill);
            BuilderUtil.SetRef(lighting, "lamp", lamp);
            BuilderUtil.SetRef(lighting, "beam", beam.transform);
            BuilderUtil.SetRef(lighting, "sea", seaPlane.GetComponent<Renderer>());
            BuilderUtil.SetRef(lighting, "music", music);
            BuilderUtil.SetRef(lighting, "flameBurst", burst);

            var keepsakeGo = new GameObject("Keepsake");
            keepsakeGo.transform.SetParent(logic.transform, false);
            KeepsakeController keepsake = keepsakeGo.AddComponent<KeepsakeController>();
            BuilderUtil.SetRef(keepsake, "tuning", tuning);
            BuilderUtil.SetRef(keepsake, "gatewayAnchor", gatewayAnchor);
            BuilderUtil.SetRef(keepsake, "hapticRequested", haptics);
            BuilderUtil.SetRef(keepsake, "lightIsLit", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.LightIsLit));
            BuilderUtil.SetRef(keepsake, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
            BuilderUtil.SetRef(keepsake, "lightSequenceFinished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.LightSequenceFinished));
            BuilderUtil.SetRef(keepsake, "keepsakeSeen", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.KeepsakeSeen));
            BuilderUtil.SetRef(keepsake, "keepsakeOpened", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.KeepsakeOpened));
            BuilderUtil.SetRef(keepsake, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(keepsake, "hintContextChanged", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.HintContextChanged));
            BuilderUtil.SetRef(keepsake, "boxVisual", boxVisual);
            BuilderUtil.SetRef(keepsake, "box", musicBox);
            BuilderUtil.SetRef(keepsake, "key", key);
            if (lid != null)
            {
                BuilderUtil.SetRef(keepsake, "lid", lid);
            }
            BuilderUtil.SetRef(keepsake, "reveal", reveal);
            BuilderUtil.SetRef(keepsake, "sfx", sfx);
            BuilderUtil.SetRef(keepsake, "notchClick", ChapterAssetsBuilder.Clip("SFX_KeyClick"));
            SetArray(keepsake, "moreNotchClicks", new Object[] { ChapterAssetsBuilder.Clip("SFX_KeyClick_02"), ChapterAssetsBuilder.Clip("SFX_KeyClick_03") });
            BuilderUtil.SetRef(keepsake, "tune", tune);

            var endingGo = new GameObject("Ending");
            endingGo.transform.SetParent(logic.transform, false);
            EndingDirector ending = endingGo.AddComponent<EndingDirector>();
            BuilderUtil.SetRef(ending, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
            BuilderUtil.SetRef(ending, "endingFinished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.EndingFinished));
            BuilderUtil.SetRef(ending, "radioFadeRequested", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.RadioFadeRequested));
            BuilderUtil.SetRef(ending, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(ending, "ship", ship.transform);
            BuilderUtil.SetRef(ending, "horn", horn);
            BuilderUtil.SetRef(ending, "music", endMusic);
            BuilderUtil.SetRef(ending, "title", title);

            var visGo = new GameObject("PresentVisibility");
            visGo.transform.SetParent(logic.transform, false);
            ChapterStateVisibility vis = visGo.AddComponent<ChapterStateVisibility>();
            BuilderUtil.SetRef(vis, "chapterStateApplied", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateApplied));
            BuilderUtil.SetRef(vis, "target", present);
            var visSo = new SerializedObject(vis);
            SerializedProperty hidden = visSo.FindProperty("hiddenIn");
            hidden.arraySize = 1;
            hidden.GetArrayElementAtIndex(0).enumValueIndex = (int)ChapterState.Memory;
            visSo.ApplyModifiedPropertiesWithoutUndo();

            FurnitureColliders.LampRoom(present.transform, log); // what the drawn hands stop at (02-gameplay.md controls)
            BuildViews();
            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: lamp room (LampRoom_Wide, r 3 m), player on foot at {LampRoomLayout.Stand}, puzzle (tray, match, mirror, 3 of {sockets.Length} lens panels, lens), music box, radio {radio.name}, lights, sea + Ship1, title");
        }

        /// <summary>World point from an offset in the old seated frame (the 360° scenes' viewpoint; x right, y up, z forward).</summary>
        public static Vector3 PlayerPoint(Vector3 offset)
        {
            return new Vector3(Seat.x, 0f, Seat.z) + PlayerDir(new Vector3(offset.x, 0f, offset.z)) + Vector3.up * offset.y;
        }

        /// <summary>Direction from the player's frame to the world.</summary>
        public static Vector3 PlayerDir(Vector3 v) => Quaternion.Euler(0f, SeatYaw, 0f) * v;

        private static void BuildViews()
        {
            var views = new GameObject("CaptureViews");
            Vector3 eye = LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight;
            View(views, "L1_Lamp", eye, Quaternion.Euler(10f, LampRoomLayout.StandYaw, 0f));
            View(views, "L2_Table", eye, Quaternion.LookRotation(LampRoomLayout.RepairTable - eye));
            View(views, "L3_Mirror", eye, Quaternion.LookRotation(LampRoomLayout.MirrorStand - eye));
            View(views, "L4_MusicBox", eye, Quaternion.LookRotation(LampRoomLayout.MusicBox - eye));
        }

        private static void View(GameObject parent, string name, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("CaptureView_" + name);
            go.transform.SetParent(parent.transform, false);
            go.transform.SetPositionAndRotation(position, rotation);
        }

        private static GameObject PlaceRoom(Transform parent, StringBuilder log)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Quest3ArtBuilder.LampRoomPrefab);
            if (prefab == null)
            {
                throw new System.InvalidOperationException($"Missing {Quest3ArtBuilder.LampRoomPrefab} (ArtImportBuilder first).");
            }
            var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(room, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            room.transform.SetParent(parent, false);
            log.AppendLine($"[LampRoom] room {room.name} unpacked");
            Transform socket = FindDeep(room.transform, "MusicBox_Socket");
            if (socket != null && (socket.position - LampRoomLayout.MusicBox).magnitude > 0.1f)
            {
                log.AppendLine($"WARNING: [LampRoom] MusicBox_Socket at {socket.position} but LampRoomLayout.MusicBox is {LampRoomLayout.MusicBox}: update the layout");
            }
            return room;
        }

        // ---------------------------------------------------------------- real props over the puzzle objects

        /// <summary>Matchbox_Quest3 outer size (README), m.</summary>
        private static readonly Vector3 MatchboxSize = new Vector3(0.0365f, 0.0155f, 0.052f);

        /// <summary>Mirror_Quest3: mirror centre (Pitch_Pivot, knob axis) above the base, m (README: 30 cm).</summary>
        private const float MirrorCentreAboveBase = 0.30f;

        /// <summary>
        /// Empty child that cancels its parent's scale (the puzzle objects are scaled primitives), so a model placed under
        /// it keeps its real size and still moves with the object. Valid because the child is not rotated against the
        /// parent's scale axes.
        /// </summary>
        private static Transform UnscaledHolder(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 s = parent.lossyScale;
            go.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            return go.transform;
        }

        /// <summary>Visual only: the art prefab without colliders (the puzzle object keeps its own grab volume).</summary>
        private static GameObject PlaceVisual(string prefabPath, Transform parent, string name)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(prefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
            return go;
        }

        private static void HideRenderer(GameObject go)
        {
            go.GetComponent<Renderer>().enabled = false;
        }

        /// <summary>Sleeve on the box, drawer on the sliding tray (both keep their grab logic; the greybox is hidden).</summary>
        private static void DressMatchbox(GameObject box, GameObject tray)
        {
            GameObject model = PlaceVisual(Quest3ArtBuilder.MatchboxPrefab, UnscaledHolder(box.transform, "MatchboxVisual"), "Matchbox_Model");
            model.transform.localPosition = Vector3.down * (MatchboxSize.y * 0.5f); // pivot at the bottom face
            Transform drawer = FindChild(model.transform, "Drawer");
            drawer.SetParent(UnscaledHolder(tray.transform, "DrawerVisual"), true);
            HideRenderer(box);
            HideRenderer(tray);
        }

        /// <summary>Matchstick model on the grabbed match (pivot mid-stick, head +Z like the greybox).</summary>
        private static void DressMatch(GameObject match, GameObject head)
        {
            PlaceVisual(Quest3ArtBuilder.MatchstickPrefab, UnscaledHolder(match.transform, "MatchVisual"), "Matchstick_Model");
            HideRenderer(match);
            HideRenderer(head);
        }

        /// <summary>
        /// Swivel-stand mirror: base on the stand pillar, head centre on the puzzle mirror's pivot; MirrorStandVisual turns
        /// the yoke and tilts the head to the puzzle mirror's normal. The greybox glass is hidden.
        /// </summary>
        private static void DressMirror(Transform parent, Transform mirror)
        {
            Vector3 flat = Vector3.ProjectOnPlane(mirror.forward, Vector3.up).normalized;
            var stand = PlaceVisual(Quest3ArtBuilder.MirrorPrefab, parent, "MirrorStand_Model");
            stand.transform.SetPositionAndRotation(mirror.position - Vector3.up * MirrorCentreAboveBase, Quaternion.LookRotation(flat, Vector3.up));
            HideRenderer(FindChild(mirror, "Glass").gameObject);
            MirrorStandVisual visual = stand.AddComponent<MirrorStandVisual>();
            BuilderUtil.SetRef(visual, "source", mirror);
            BuilderUtil.SetRef(visual, "yawPivot", FindChild(stand.transform, "Yaw_Pivot"));
            BuilderUtil.SetRef(visual, "pitchPivot", FindChild(stand.transform, "Pitch_Pivot"));
            var so = new SerializedObject(visual);
            so.FindProperty("restNormal").vector3Value = flat;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            throw new System.InvalidOperationException($"'{name}' missing under {root.name}.");
        }

        private static GameObject PlaceRadio(Transform parent, Vector3 position, StringBuilder log)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.RadioPrefab);
            var radio = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            radio.transform.SetParent(parent, false);
            radio.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, TableYaw + 160f, 0f));
            AddSpeaker(radio.transform);
            return radio;
        }

        /// <summary>The father's voice comes out of this radio (3D) with its small light (shared with the boat radio).</summary>
        public static RadioSpeaker AddSpeaker(Transform radio)
        {
            var go = new GameObject("RadioSpeaker");
            go.transform.SetParent(radio, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            RadioSpeaker speaker = go.AddComponent<RadioSpeaker>();
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 0.6f;
            source.maxDistance = 10f;
            source.dopplerLevel = 0f;
            GameObject led = Prim(PrimitiveType.Sphere, go.transform, "Led", new Vector3(0f, 0.02f, 0f), Vector3.one * 0.008f,
                Unlit("M_RadioLed", new Color(1f, 0.55f, 0.2f)), false);
            BuilderUtil.SetRef(speaker, "anchor", ChapterAssetsBuilder.Load<RadioSpeakerAnchor>(ChapterAssetsBuilder.SpeakerAnchorPath));
            BuilderUtil.SetRef(speaker, "source", source);
            BuilderUtil.SetRef(speaker, "led", led);
            return speaker;
        }

        private static GameObject PlaceMusicBox(Transform parent, Vector3 position, out Grabbable box, out Grabbable key, out Transform lid)
        {
            // The box stands on the room model's desk (a shelf on the wall, top 0.80 m): no shelf of our own.
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.MusicBoxPrefab);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = KeepsakeName;
            inst.transform.SetParent(parent, false);
            inst.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, LampRoomLayout.KeyFacingAxisYaw(position), 0f)); // key toward the room
            box = inst.AddComponent<Grabbable>();
            SetGrab(box, GrabMode.Free, GrabButton.Grip, null);
            Transform keyT = FindDeep(inst.transform, "Winding_Key");
            lid = FindDeep(inst.transform, "Lid");
            var keyRoot = new GameObject("KeyTwist");
            keyRoot.transform.SetParent(inst.transform, false);
            keyRoot.transform.position = keyT != null ? keyT.position : position;
            // Twist axis (local +Z) = the key's shaft, out of the box side.
            keyRoot.transform.rotation = Quaternion.LookRotation(inst.transform.right * -1f, Vector3.up);
            if (keyT != null)
            {
                keyT.SetParent(keyRoot.transform, true);
            }
            key = keyRoot.AddComponent<Grabbable>();
            SetGrab(key, GrabMode.Twist, GrabButton.Trigger, null);
            return inst;
        }

        private static GameObject PlaceShip(Transform parent, StringBuilder log)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.ShipPrefab);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ship.transform.SetParent(parent, false);
            // Heading +X across the sea window toward the reef at (0, SeaY, −150); it turns away (+70°) in the ending.
            ship.transform.SetPositionAndRotation(new Vector3(-45f, SeaY, -150f), Quaternion.Euler(0f, 90f, 0f));
            return ship;
        }

        /// <summary>
        /// PuzzleLens under the lens yaw root, at the model's Lens_Pivot. One <c>PanelSocket_b{band}_s{segment}</c> per
        /// glass panel the model offers (bands 0–4, 60 of them): origin = the panel's centre (the FBX's Socket_ empty),
        /// +Z = outward from the lens axis, +Y = up, so a loose panel at that pose sits exactly where the fixed one was.
        /// The pose comes from the geometry (panel centre and the axis), not from the FBX empties' rotations, so it does
        /// not depend on the exporter's axis conversion.
        /// </summary>
        private static GameObject PlaceLens(Transform lensYaw, Transform lensPivot, StringBuilder log, out Transform[] sockets,
            out Transform[] glass)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.PuzzleLensPrefab);
            var lens = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(lens, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            lens.name = "PuzzleLens";
            lens.transform.SetParent(lensYaw, false);
            lens.transform.localPosition = Vector3.zero; // the yaw root stands on the pivot
            lens.transform.localRotation = Quaternion.identity;
            var socketList = new System.Collections.Generic.List<Transform>();
            var glassList = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in lens.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(Quest3ArtBuilder.PuzzleLensPanelPrefix, System.StringComparison.Ordinal))
                {
                    continue;
                }
                string id = t.name.Substring(Quest3ArtBuilder.PuzzleLensPanelPrefix.Length); // "2_s7"
                Transform marker = FindDeep(lens.transform, Quest3ArtBuilder.PuzzleLensSocketPrefix + id);
                Vector3 centre = marker != null ? marker.position : t.position;
                Vector3 outward = Vector3.ProjectOnPlane(centre - lensPivot.position, Vector3.up).normalized;
                var socket = new GameObject("PanelSocket_b" + id);
                socket.transform.SetParent(lens.transform, false);
                socket.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(outward, Vector3.up));
                socketList.Add(socket.transform);
                glassList.Add(t);
            }
            if (socketList.Count == 0)
            {
                throw new System.InvalidOperationException($"PuzzleLens prefab has no {Quest3ArtBuilder.PuzzleLensPanelPrefix}* panels.");
            }
            sockets = socketList.ToArray();
            glass = glassList.ToArray();
            log.AppendLine($"[LampRoom] PuzzleLens at {lensPivot.position}: {sockets.Length} panel sockets (random 3 go missing each load)");
            return lens;
        }

        /// <summary>
        /// One loose lens panel: a Grabbable root (+Z = the panel's outward face, as at its socket) with an empty "Visual"
        /// child that the puzzle fills with the picked panel's mesh at load, and the tray pose it lies in.
        /// </summary>
        private static Grabbable LoosePanel(Transform parent, int index, Material glass, Vector3 home, Quaternion rotation,
            out Transform homePose)
        {
            var homeGo = new GameObject("LensPanelHome_" + index);
            homeGo.transform.SetParent(parent, false);
            homeGo.transform.SetPositionAndRotation(home, rotation);
            homePose = homeGo.transform;
            var root = new GameObject("LensPanel_" + index);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(home, rotation);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>();
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glass;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.08f;
            col.isTrigger = true;
            Grabbable g = root.AddComponent<Grabbable>();
            SetGrab(g, GrabMode.Free, GrabButton.Grip, null);
            return g;
        }

        /// <summary>Faint preview of a loose panel on its socket: inactive, with an empty "Visual" the puzzle fills at load.</summary>
        private static GameObject PanelGhost(Transform parent, int index, Material material)
        {
            var go = new GameObject("PanelGhost_" + index);
            go.transform.SetParent(parent, false);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<MeshFilter>();
            var r = visual.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        private static void SetGrab(Grabbable g, GrabMode mode, GrabButton button, Transform grabPoint, float slideTravelScaled = -1f)
        {
            var so = new SerializedObject(g);
            so.FindProperty("mode").enumValueIndex = (int)mode;
            so.FindProperty("button").enumValueIndex = (int)button;
            if (grabPoint != null)
            {
                so.FindProperty("grabPoint").objectReferenceValue = grabPoint;
            }
            if (slideTravelScaled >= 0f)
            {
                so.FindProperty("slideTravel").floatValue = slideTravelScaled;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Handle(Transform parent, string name, Vector3 world)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = world;
            return go.transform;
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                throw new System.InvalidOperationException($"{target.GetType().Name} has no '{property}'.");
            }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static Transform FindDeep(Transform root, string name)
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

        private static void Hide(Transform root, string name)
        {
            Transform t = FindDeep(root, name);
            if (t != null)
            {
                t.gameObject.SetActive(false);
            }
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Color color, bool collider)
        {
            return Prim(PrimitiveType.Cube, parent, name, position, size, Lit("M_" + ColorName(color), color, 0.7f), collider);
        }

        private static void Pillar(Transform parent, string name, Vector3 top, Color color)
        {
            float h = Mathf.Max(0.05f, top.y);
            Prim(PrimitiveType.Cylinder, parent, name, new Vector3(top.x, h * 0.5f, top.z), new Vector3(0.04f, h * 0.5f, 0.04f),
                Lit("M_" + ColorName(color), color, 0.7f), false);
        }

        private static string ColorName(Color c) => ColorUtility.ToHtmlStringRGB(c);

        public static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 scale,
            Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            // Every parent is the scene root, Present (at the origin) or a prop: the position is in the parent's frame.
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null && !collider)
            {
                Object.DestroyImmediate(c);
            }
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static Light AddLight(Transform parent, string name, LightType type, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Light l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        public static Material Lit(string name, Color color, float roughness, float metallic = 0f)
        {
            Material m = MaterialAsset(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 1f - roughness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Unlit(string name, Color color)
        {
            Material m = MaterialAsset(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Transparent(string name, Color color)
        {
            Material m = MaterialAsset(name, "Universal Render Pipeline/Unlit");
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material MaterialAsset(string name, string shaderName)
        {
            BuilderUtil.EnsureFolder(MaterialsDir);
            string path = MaterialsDir + "/" + name + ".mat";
            Shader shader = Shader.Find(shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            return m;
        }

        /// <summary>Open cone along +Z: the visible beam (40 m, 3 m radius at the far end), 24 sides.</summary>
        private static Mesh ConeMesh()
        {
            string path = MaterialsDir + "/BeamCone.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "BeamCone" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const int sides = 24;
            var v = new Vector3[sides * 2];
            var tris = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                v[i] = new Vector3(Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.08f, 0.1f);
                v[sides + i] = new Vector3(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, 40f);
                int n = (i + 1) % sides;
                int k = i * 6;
                tris[k] = i; tris[k + 1] = sides + i; tris[k + 2] = n;
                tris[k + 3] = n; tris[k + 4] = sides + i; tris[k + 5] = sides + n;
            }
            mesh.Clear();
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
