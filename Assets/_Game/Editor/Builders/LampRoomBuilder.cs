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
    /// Builds the <c>LampRoom</c> scene (03-content.md §3–5): the modeler's lamp room v3 (LampRoom_Quest3.fbx, interior Ø 4.4 m,
    /// unpacked), the player standing at <see cref="LampRoomLayout.Stand"/> facing the lens hole, standing still (no walking; the seat has
    /// <c>startOnFoot</c>), the 7-step puzzle props at the standing-height positions of <see cref="LampRoomLayout"/>
    /// (a greybox support for the mirror; the 3 loose lens panels lie on the model's display table), the music box on the
    /// model's shelf, the radio,
    /// cold → warm lights, the beam, a sea plane below the windows with Ship1 for the ending, and the title card.
    /// Everything the player sees is under <c>Present</c>. Idempotent.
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

        // Positions: LampRoomLayout (03-content.md §3 layout table). The model's display table (v4: 1.1 × 0.52 m, top 0.52 m)
        // holds the 3 nested lens pieces L/M/S (Prop_SpareLens_*, Ø 45 / 31 / 18 cm) where the model puts them.

        /// <summary>Yaw of the repair table (its front, local +Z, faces the lens); its props are placed in this frame.</summary>
        private static float TableYaw => LampRoomLayout.YawTowardAxis(LampRoomLayout.RepairTable);

        /// <summary>Offset in the repair table's frame (x right, z toward the lens) to the world.</summary>
        private static Vector3 TableDir(Vector3 v) => Quaternion.Euler(0f, TableYaw, 0f) * v;

        private static readonly Color LampYellow = new Color32(0xF4, 0xC6, 0x6B, 0xFF);
        private static readonly Color Amber = new Color32(0xB8, 0x79, 0x36, 0xFF);
        private static readonly Color DeepSea = new Color32(0x03, 0x21, 0x41, 0xFF);
        /// <summary>Sea seen from the gallery: the Sea1 deep water colour (WaterSurfaceBuilder.DeepColor) darkened, so the
        /// sky reflection on the smooth plane carries the light.</summary>
        private static readonly Color LampRoomSea = new Color32(0x1A, 0x4A, 0x50, 0xFF);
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
            // Lamp room v4: the vendor lens (Lens_Glass + Lens_Frame) has the Ø 45 cm bull's-eye hole and stays visible; the
            // three Prop_SpareLens_* pieces on the display table are the loose pieces (PuzzleLens is no longer placed).
            Transform[] ringSlots = FindLensSlots(roomT, lensPivot, log);
            // The room prefab carries a music box on MusicBox_Socket, 1.8 m from the eye: out of the 0.7 m seated reach
            // (03-content.md §3). The keepsake is placed at the layout's spot instead; the socket copy is hidden.
            Hide(roomT, "MusicBox");

            // Start point (the BoatSeat registers in the seat anchor; startOnFoot makes the shore controller stand the player
            // here, facing the lens hole). No walking (user 2026-12-12): every puzzle object is within reach of this point.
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
            // The player stands still in front of the hole, so the hole must start facing them (the door side), not at random.
            // Aiming the mirror while standing still (user 2026-12-12 "hard", playtest 2026-12-18 "very hard"): hit radius
            // at least 10 cm on the wick.
            if (tuning.lensHoleRandom || tuning.mirrorHitRadius < MirrorHitRadiusMin)
            {
                var tuningSo = new SerializedObject(tuning);
                tuningSo.FindProperty("lensHoleRandom").boolValue = false;
                tuningSo.FindProperty("mirrorHitRadius").floatValue = Mathf.Max(MirrorHitRadiusMin, tuning.mirrorHitRadius);
                tuningSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(tuning);
                log.AppendLine("[LampRoom] PuzzleTuning: lensHoleRandom false (the hole faces the fixed stand), mirrorHitRadius >= 0.10 m");
            }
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

            // The three nested pieces on the display table are the grabbables (Prop_SpareLens_L/M/S: Free mode, Grip); each fits
            // only its own slot (LensSlot_L/M/S, all at the hole centre, turning with the lens: the slots are under
            // Lens_Pivot, which is under the yaw root). A piece's pivot is the hole centre, so a seated piece takes the slot's pose.
            Material ghostMaterial = Transparent("M_RingGhost", new Color(0.55f, 0.8f, 1f, 0.25f));
            var rings = new Grabbable[3];
            var ghosts = new Object[3];
            Vector3[] pieceHomes = LampRoomLayout.StackHomes(tuning.ringCount);
            for (int i = 0; i < 3; i++)
            {
                rings[i] = SpareLensPiece(roomT, SpareLensNames[i], ringSlots[i], ghostMaterial, out ghosts[i], log);
                if (rings[i] != null)
                {
                    // Off the model's display table (out of reach) onto the lens table next to the player, fanned L → M → S.
                    rings[i].transform.position = pieceHomes[i];
                }
            }
            PlaceTable(present.transform, "LensTable", LampRoomLayout.LensTable);
            log.AppendLine($"[LampRoom] vendor lens with bull's-eye hole; 3 pieces L/M/S fanned on the lens table at the player's left; hole yaw {(tuning.lensHoleRandom ? "random" : "at the door")} at load");

            // Repair table with the matchbox (tray slides along the box) and the radio.
            Vector3 tableTop = LampRoomLayout.RepairTable;
            // Old chipped wooden table (Quest3ArtBuilder.RepairTablePrefab, user request 2026-12-12): same 0.6 × 0.04 ×
            // 0.5 m top centred on tableTop (top surface 0.74 m) with its BoxCollider; origin on the floor below.
            PlaceTable(present.transform, "RepairTable", tableTop);
            // Real matchbox size (Matchbox_Quest3: 36.5 × 15.5 × 52 mm, the tray slides along the box's +Z).
            GameObject matchbox = Box(present.transform, "Matchbox", tableTop + TableDir(MatchboxOnTable) + Vector3.up * (0.02f + MatchboxSize.y * 0.5f),
                MatchboxSize, new Color32(0x9C, 0x3B, 0x2A, 0xFF), false);
            matchbox.transform.rotation = Quaternion.Euler(0f, TableYaw + 90f, 0f);
            var trayGo = Box(matchbox.transform, "Tray", Vector3.zero, Vector3.one, new Color32(0xD8, 0xC8, 0xA0, 0xFF), false);
            trayGo.transform.localScale = new Vector3(0.9f, 0.8f, 0.95f);
            Grabbable trayGrab = trayGo.AddComponent<Grabbable>();
            SetGrab(trayGrab, GrabMode.Slide, GrabButton.Trigger, null, tuning.trayTravel);
            var striker = new GameObject("Striker");
            striker.transform.SetParent(matchbox.transform, false);
            striker.transform.localPosition = new Vector3(0.5f, 0f, 0f);
            striker.transform.localRotation = Quaternion.LookRotation(Vector3.forward, Vector3.right);
            // The drawer floor is 6.1 mm below centre. Allow 1.2 mm for the largest match head across LODs.
            GameObject match = Prim(PrimitiveType.Cube, present.transform, "Match", trayGo.transform.position - trayGo.transform.up * 0.0049f,
                new Vector3(0.004f, 0.004f, 0.05f), Lit("M_MatchWood", new Color32(0xE0, 0xC8, 0x90, 0xFF), 0.8f), false);
            match.transform.rotation = matchbox.transform.rotation;
            var head = Prim(PrimitiveType.Sphere, match.transform, "Head", new Vector3(0f, 0f, 0.46f), new Vector3(1.6f, 1.6f, 0.15f),
                Lit("M_MatchHead", new Color32(0x8A, 0x20, 0x1A, 0xFF), 0.7f), false);
            Grabbable matchGrab = match.AddComponent<Grabbable>();
            SetGrab(matchGrab, GrabMode.Free, GrabButton.Either, null); // Grip or Trigger (user 2026-12-12)
            GameObject sparks = Prim(PrimitiveType.Sphere, present.transform, "Sparks", Vector3.zero, Vector3.one * 0.01f, Unlit("M_Spark", LampYellow), false);
            Grabbable boxGrab = matchbox.AddComponent<Grabbable>();
            SetGrab(boxGrab, GrabMode.Free, GrabButton.Grip, null, extraReach: .03f);
            DressMatchbox(matchbox, trayGo);
            DressMatch(match, head);
            FurnitureColliders.HeldBox(boxGrab, new Bounds(Vector3.zero, Vector3.one));
            FurnitureColliders.HeldBox(matchGrab, new Bounds(Vector3.zero, Vector3.one), trayGo.transform);
            GameObject radio = PlaceRadio(present.transform, tableTop + TableDir(new Vector3(-0.15f, 0f, -0.1f)) + Vector3.up * 0.02f, log);

            // Mirror on its swivel stand at the player's front right, in a visible sun shaft from the west windows.
            Vector3 mirrorPos = LampRoomLayout.MirrorStand;
            Vector3 toSun = -sun.transform.forward;
            Pedestal(present.transform, "MirrorStand", mirrorPos - Vector3.up * MirrorCentreAboveBase);
            var mirror = new GameObject("Mirror");
            mirror.transform.SetParent(present.transform, false);
            // Starts half toward the sun, half toward the lens wall: lit from the first frame, its spot on the wall ahead.
            Vector3 startNormal = Vector3.ProjectOnPlane(toSun, Vector3.up).normalized + Vector3.back;
            mirror.transform.SetPositionAndRotation(mirrorPos, Quaternion.LookRotation(startNormal.normalized));
            GameObject glass = Prim(PrimitiveType.Cylinder, mirror.transform, "Glass", Vector3.zero, new Vector3(0.25f, 0.005f, 0.25f),
                Lit("M_MirrorGlass", new Color(0.85f, 0.9f, 0.95f), 0.05f, 1f), false);
            glass.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            DressMirror(present.transform, mirror.transform);
            // Rim of the visible frame (upright at rest: its vertical half-size), so the edge the player sees is the one
            // that is grabbed, and the hidden glass matches it as the surface the drawn hands stop at.
            float rimRadius = 0.125f;
            Transform frame = FindDeep(present.transform.Find("MirrorStand_Model"), "Frame_Mesh");
            Renderer frameRenderer = frame != null ? frame.GetComponent<Renderer>() : null;
            if (frameRenderer != null && frameRenderer.bounds.extents.y > 0.08f && frameRenderer.bounds.extents.y < 0.25f)
            {
                rimRadius = frameRenderer.bounds.extents.y;
            }
            else
            {
                log.AppendLine("WARNING: [LampRoom] mirror Frame_Mesh not measured; rim radius 0.125 m");
            }
            glass.transform.localScale = new Vector3(rimRadius * 2f, 0.005f, rimRadius * 2f);
            FurnitureColliders.AddMeshSurface(glass.transform, glass.GetComponent<MeshFilter>().sharedMesh);
            log.AppendLine($"[LampRoom] mirror held by its rim only (radius {rimRadius:F3} m, reach {LampRoomLayout.MirrorRimReach:F2} m), glass is a hand surface");
            Grabbable mirrorGrab = mirror.AddComponent<Grabbable>();
            SetGrab(mirrorGrab, GrabMode.Gimbal, GrabButton.Grip,
                Handle(mirror.transform, "FrameHandle", mirror.transform.TransformPoint(Vector3.up * rimRadius)));
            // Reach and highlight on the visible stand head (the puzzle mirror's own glass is hidden; user 2026-12-12 "hard to grab").
            Transform headPivot = FindChild(present.transform.Find("MirrorStand_Model"), "Yaw_Pivot");
            var mirrorGrabSo = new SerializedObject(mirrorGrab);
            Renderer[] headRenderers = frameRenderer != null ? new[] { frameRenderer } : headPivot.GetComponentsInChildren<Renderer>(true);
            SerializedProperty reachProp = mirrorGrabSo.FindProperty("reachRenderers");
            reachProp.arraySize = headRenderers.Length;
            for (int i = 0; i < headRenderers.Length; i++)
            {
                reachProp.GetArrayElementAtIndex(i).objectReferenceValue = headRenderers[i];
            }
            mirrorGrabSo.FindProperty("rimRadius").floatValue = rimRadius;
            mirrorGrabSo.FindProperty("rimReach").floatValue = LampRoomLayout.MirrorRimReach;
            mirrorGrabSo.ApplyModifiedPropertiesWithoutUndo();
            GameObject spot = Prim(PrimitiveType.Quad, present.transform, "LightSpot", Vector3.zero, Vector3.one * 0.1f,
                Unlit("M_LightSpot", new Color(1f, 0.92f, 0.7f)), false);
            // Sunlight made visible (user 2026-12-12 "no light to solve it"): a soft shaft from the window to the mirror,
            // a narrow spot light on the mirror, and the reflected ray from the mirror to its spot (LampPuzzleController).
            const float shaftLength = 1.3f;
            GameObject shaft = Prim(PrimitiveType.Cylinder, present.transform, "SunShaft", mirrorPos + toSun * (shaftLength * 0.5f + 0.05f),
                new Vector3(0.24f, shaftLength * 0.5f, 0.24f), Transparent("M_SunShaft", new Color(1f, 0.88f, 0.6f, 0.10f)), false);
            shaft.transform.rotation = Quaternion.FromToRotation(Vector3.up, toSun);
            Light sunPatch = AddLight(present.transform, "SunPatchLight", LightType.Spot, new Color(1f, 0.88f, 0.65f), 4f, 3f);
            sunPatch.transform.SetPositionAndRotation(mirrorPos + toSun * 1.4f, Quaternion.LookRotation(-toSun));
            sunPatch.spotAngle = 14f;
            var reflected = new GameObject("ReflectedBeam");
            reflected.transform.SetParent(present.transform, false);
            reflected.SetActive(false);
            Prim(PrimitiveType.Cylinder, reflected.transform, "Core", new Vector3(0f, 0f, 0.5f), new Vector3(ReflectedBeamWidth, 0.5f, ReflectedBeamWidth),
                Transparent("M_ReflectedBeam", new Color(1f, 0.9f, 0.65f, 0.35f)), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            PaintTaskRays(shaft.transform, reflected.transform.Find("Core"));

            // Music box on its own small stand at the player's front right (the model's shelf is out of reach without
            // walking), dark until the light comes on.
            Vector3 musicBoxPos = LampRoomLayout.Keepsake;
            Pedestal(present.transform, "KeepsakeStand", musicBoxPos);
            GameObject boxVisual = PlaceMusicBox(present.transform, musicBoxPos, out Grabbable key, out Transform lid);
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
            Light beamLight = AddLight(beam.transform, "BeamLight", LightType.Spot, LampYellow, 8f, 135f);
            beamLight.spotAngle = 12f;
            var cone = new GameObject("BeamCone");
            cone.transform.SetParent(beam.transform, false);
            cone.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            var coneR = cone.AddComponent<MeshRenderer>();
            // Two nested shells at 0.07 each add up to ~0.14 in the core and fade outward; BeamFade fades it along its length.
            Material beamMat = Transparent("M_BeamCone", new Color(LampYellow.r, LampYellow.g, LampYellow.b, 0.07f));
            beamMat.SetTexture("_BaseMap", BeamFade());
            coneR.sharedMaterial = beamMat;
            coneR.shadowCastingMode = ShadowCastingMode.Off;

            // The sea below and the ending's ship on its way to the reef, 150 m out toward the sea window.
            // The gallery shares the crossing's optical inputs. Its plane must keep the ship's height, independent
            // of the rowing shader's global wave level at zero.
            GameObject seaPlane = Prim(PrimitiveType.Plane, present.transform, "Sea", new Vector3(0f, SeaY, -150f),
                new Vector3(60f, 1f, 60f), Lit("M_SeaPlaceholder", LampRoomSea, 0.12f), false);
            GameObject ship = PlaceShip(present.transform, log);
            Transform sail = Handle(ship.transform, "SailTarget", ship.transform.position + Vector3.up * 7f);

            // The reef the ship is heading for (16-scene-script.md scene 9): visible rocks 150 m out on the ship's course.
            PlaceReef(present.transform, log);

            // Title card with the game's name as text, then the credits pages under it (EndingCardsBuilder).
            // Keep the title at the same window as the approaching ship.
            Vector3 standEye = LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight;
            GameObject title = EndingCardsBuilder.Title(present.transform, new Vector3(-1.83f, 1.75f, .22f), standEye);
            GameObject creditsTeam = EndingCardsBuilder.CreditsPage(present.transform, "CreditsTeam", new Vector3(-1.83f, 1.22f, .22f), standEye,
                EndingCardsBuilder.TeamHeading, EndingCardsBuilder.TeamBody);
            GameObject creditsSound = EndingCardsBuilder.CreditsPage(present.transform, "CreditsSound", new Vector3(-1.83f, 1.22f, .22f), standEye,
                EndingCardsBuilder.SoundHeading, EndingCardsBuilder.SoundBody);

            AudioSource sfx = ChapterAssetsBuilder.Source(logic.transform, "PuzzleSfx", null, true, minDistance: 1f, maxDistance: 8f, volume: 0.7f);
            sfx.transform.position = new Vector3(0f, 1f, 0.75f);
            AudioSource music = ChapterAssetsBuilder.Source(logic.transform, "LightMusic", ChapterAssetsBuilder.Clip("Music_LightOn"), false);
            AudioSource burst = ChapterAssetsBuilder.Source(logic.transform, "FlameBurst", ChapterAssetsBuilder.Clip("SFX_FlameBurst"), true);
            burst.transform.position = wickPos;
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
            SetArray(grabber, "grabbables", new Object[] { trayGrab, matchGrab, boxGrab, mirrorGrab, rings[0], rings[1], rings[2], lensGrab, key, logbookGrab, oilCanGrab });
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
            BuilderUtil.SetRef(puzzle, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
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
            InstallMirrorLight(present.transform, puzzle, log);
            BuilderUtil.SetRef(puzzle, "flame", flame);
            SetArray(puzzle, "rings", rings);
            SetArray(puzzle, "ringSlots", ringSlots);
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
            BuilderUtil.SetRef(lighting, "sail", sail);
            BuilderUtil.SetRef(lighting, "chapterStateApplied", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateApplied));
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
            PrepareWindingKey(keepsake, key);
            if (lid != null)
            {
                BuilderUtil.SetRef(keepsake, "lid", lid);
            }
            BuilderUtil.SetRef(keepsake, "reveal", reveal);
            BuilderUtil.SetRef(keepsake, "sfx", sfx);
            BuilderUtil.SetRef(keepsake, "notchClick", ChapterAssetsBuilder.Clip("SFX_KeyClick"));
            SetArray(keepsake, "moreNotchClicks", new Object[] { ChapterAssetsBuilder.Clip("SFX_KeyClick_02"), ChapterAssetsBuilder.Clip("SFX_KeyClick_03") });
            InstallMemory(logic.transform, boxVisual.transform);

            var endingGo = new GameObject("Ending");
            endingGo.transform.SetParent(logic.transform, false);
            EndingDirector ending = endingGo.AddComponent<EndingDirector>();
            BuilderUtil.SetRef(ending, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateApplied));
            BuilderUtil.SetRef(ending, "gatewayAnchor", gatewayAnchor);
            BuilderUtil.SetRef(ending, "sail", sail);
            BuilderUtil.SetRef(ending, "beam", beam.transform);
            BuilderUtil.SetRef(ending, "distantHorn", ChapterAssetsBuilder.Source(ship.transform, "DistantHorn", horn.clip,
                true, minDistance: 40f, maxDistance: 400f, volume: .22f));
            var endingSo = new SerializedObject(ending);
            endingSo.FindProperty("shipSpeed").floatValue = .85f;
            endingSo.ApplyModifiedPropertiesWithoutUndo();
            BuilderUtil.SetRef(ending, "endingFinished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.EndingFinished));
            BuilderUtil.SetRef(ending, "radioFadeRequested", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.RadioFadeRequested));
            BuilderUtil.SetRef(ending, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(ending, "ship", ship.transform);
            BuilderUtil.SetRef(ending, "horn", horn);
            BuilderUtil.SetRef(ending, "music", endMusic);
            BuilderUtil.SetRef(ending, "title", title);

            // Guide cards G02–G09 (06-ui-ux.md; rules in PuzzleGuides).
            var guidesGo = new GameObject("Guides");
            guidesGo.transform.SetParent(logic.transform, false);
            LampRoomGuides guides = guidesGo.AddComponent<LampRoomGuides>();
            BuilderUtil.SetRef(guides, "guideRequested", ChapterAssetsBuilder.Load<Core.Events.StringEventChannel>(RigBuilder.Channel("GuideRequested")));
            BuilderUtil.SetRef(guides, "guideDone", ChapterAssetsBuilder.Load<Core.Events.StringEventChannel>(RigBuilder.Channel("GuideDone")));
            BuilderUtil.SetRef(guides, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(guides, "radioSpeaking", ChapterAssetsBuilder.Bool(ChapterAssetsBuilder.RadioSpeaking));
            BuilderUtil.SetRef(guides, "puzzle", puzzle);
            BuilderUtil.SetRef(guides, "keepsake", keepsake);
            BuilderUtil.SetRef(guides, "logbook", logbookCtl);
            SetArray(guides, "grabbables", new Object[] { trayGrab, matchGrab, boxGrab, mirrorGrab, rings[0], rings[1], rings[2], lensGrab, key, logbookGrab, oilCanGrab });
            SetArray(guides, "matchbox", new Object[] { boxGrab, trayGrab });
            BuilderUtil.SetRef(guides, "mirror", mirrorGrab);
            SetArray(guides, "rings", rings);
            BuilderUtil.SetRef(guides, "lensFrame", lensGrab);
            BuilderUtil.SetRef(guides, "logbookGrab", logbookGrab);
            BuilderUtil.SetRef(guides, "musicBoxKey", key);

            var creditsGo = new GameObject("Credits");
            creditsGo.transform.SetParent(logic.transform, false);
            CreditsDirector credits = creditsGo.AddComponent<CreditsDirector>();
            BuilderUtil.SetRef(credits, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
            BuilderUtil.SetRef(credits, "creditsFinished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.CreditsFinished));
            BuilderUtil.SetRef(credits, "pauseChanged", ChapterAssetsBuilder.Load<Core.Events.BoolEventChannel>(RigBuilder.Channel("PauseChanged")));
            BuilderUtil.SetRef(credits, "teamPage", creditsTeam);
            BuilderUtil.SetRef(credits, "soundPage", creditsSound);

            LampRoomFinishBuilder.Install(scene,present.transform,log);
            LightBakeBuilder.PrepareInterior(scene, present.transform, ReceiveGI.LightProbes, out _);
            FurnitureColliders.LampRoom(present.transform, log); // what the drawn hands stop at (02-gameplay.md controls)
            BuildViews();
            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: lamp room (LampRoom_Quest3 v4, r 2.2 m), player standing still at {LampRoomLayout.Stand} (no walking), puzzle within reach (repair table right, lens table left, mirror front left, music box front right, lens hole ahead), music box, radio {radio.name}, lights, sea + Ship1, title");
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
            View(views, "L4_MusicBox", eye, Quaternion.LookRotation(LampRoomLayout.Keepsake - eye));
            // The sea seen through the glass behind the lens (−Z), from the walkable ring (04-art-direction.md, 2026-12-15).
            Vector3 window = LampRoomLayout.Point(new Vector3(300f, 1.5f, LampRoomLayout.EyeHeight));
            View(views, "L5_Window", window, Quaternion.LookRotation(new Vector3(-0.35f, -0.12f, -1f)));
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
            Transform spawn = FindDeep(room.transform, "Spawn_Point");
            if (spawn != null && Vector2.Distance(new Vector2(spawn.position.x, spawn.position.z), new Vector2(LampRoomLayout.ModelSpawn.x, LampRoomLayout.ModelSpawn.z)) > 0.1f)
            {
                log.AppendLine($"WARNING: [LampRoom] Spawn_Point at {spawn.position} but LampRoomLayout.ModelSpawn is {LampRoomLayout.ModelSpawn}: update the layout");
            }
            Transform pivot = FindDeep(room.transform, "Lens_Pivot");
            if (pivot != null && (Mathf.Abs(pivot.position.x) > 0.01f || Mathf.Abs(pivot.position.z) > 0.01f))
            {
                log.AppendLine($"WARNING: [LampRoom] Lens_Pivot at {pivot.position} is off the room axis: LampRoomLayout assumes x = z = 0");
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
            // The wider cabinet sits behind the open logbook. Move its contact volume too, or it displaces the book on pickup.
            Transform cabinet = radio.transform.Find("PortableRadio");
            cabinet.SetPositionAndRotation(position + TableDir(Vector3.back * .047f), Quaternion.Euler(0f, TableYaw - 6f, 0f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(cabinet);
            Transform contact = radio.transform.Find("Radio_Body_LOD0");
            contact.position = cabinet.position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(contact);
            AddSpeaker(cabinet);
            return radio;
        }

        /// <summary>Only the physical set on the table has a pilot light.</summary>
        public static RadioSpeaker AddSpeaker(Transform radio, Transform head = null)
        {
            var go = new GameObject("RadioSpeaker");
            go.transform.SetParent(radio, false);
            go.transform.localPosition = head == null ? new Vector3(.031f, .06f, .033f) : Vector3.zero;
            RadioSpeaker speaker = go.AddComponent<RadioSpeaker>();
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 0.6f;
            source.maxDistance = 10f;
            source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = AudioMixBuilder.Group(AudioMixBuilder.Voice);
            if (head != null)
                BuilderUtil.SetRef(speaker, "head", head);
            else
            {
                var led = Prim(PrimitiveType.Sphere, go.transform, "Led",
                    new Vector3(-.062f,.002f,0f), Vector3.one*.005f, Unlit("M_RadioLed",new Color(1f,.55f,.2f)),false);
                BuilderUtil.SetRef(speaker, "led", led);
            }
            BuilderUtil.SetRef(speaker, "anchor", ChapterAssetsBuilder.Load<RadioSpeakerAnchor>(ChapterAssetsBuilder.SpeakerAnchorPath));
            BuilderUtil.SetRef(speaker, "source", source);
            return speaker;
        }

        internal static void InstallMemory(Transform logic, Transform box)
        {
            var tune = ChapterAssetsBuilder.Source(box, "MusicBoxTune", ChapterAssetsBuilder.Clip("Music_MusicBox"),
                true, minDistance: 1.5f, volume: .25f);
            var voice = ChapterAssetsBuilder.Source(box, "MemoryNarration", ChapterAssetsBuilder.CutSceneVoice("VO_Memory_01"),
                true, minDistance: 1.5f);
            tune.outputAudioMixerGroup = AudioMixBuilder.Group(AudioMixBuilder.Sfx);
            voice.outputAudioMixerGroup = AudioMixBuilder.Group(AudioMixBuilder.Voice);
            var director = logic.gameObject.AddComponent<MemoryDirector>();
            BuilderUtil.SetRef(director, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
            BuilderUtil.SetRef(director, "cutFadeRequested", IntroBuilder.CutFadeChannel());
            BuilderUtil.SetRef(director, "memoryFinished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.MemoryFinished));
            BuilderUtil.SetRef(director, "tune", tune);
            BuilderUtil.SetRef(director, "narration", voice);
        }

        private static GameObject PlaceMusicBox(Transform parent, Vector3 position, out Grabbable key, out Transform lid)
        {
            // The box stands on its stand top (LampRoomLayout.Keepsake is the top surface).
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.MusicBoxPrefab);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = KeepsakeName;
            inst.transform.SetParent(parent, false);
            inst.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, LampRoomLayout.KeyFacingYaw(position, LampRoomLayout.Stand), 0f)); // key toward the player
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
            SetGrab(key, GrabMode.Twist, GrabButton.Either, null);
            return inst;
        }

        // Enable emission on the key alone. Its normal appearance still uses the box's original brass atlas.
        public static void PrepareWindingKey(KeepsakeController keepsake, Grabbable key)
        {
            BuilderUtil.SetRef(keepsake, "key", key);
            var renderers = key.GetComponentsInChildren<Renderer>(true);
            var brass = MaterialAsset("M_WindingKey", "Universal Render Pipeline/Lit");
            if (renderers[0].sharedMaterial != brass) brass.CopyPropertiesFromMaterial(renderers[0].sharedMaterial);
            brass.EnableKeyword("_EMISSION");
            brass.SetColor("_EmissionColor", Color.black);
            brass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(brass);
            foreach (Renderer renderer in renderers) renderer.sharedMaterial = brass;

            // The brass loop is almost edge-on from the player's standing position.
            var glow = LightMarker(key.transform.parent, "KeyGlow",
                SoftSpot("M_KeyGlow", new Color(1f, .63f, .12f, .48f), 0f, 1f), .079f);
            Vector3 shaft = key.transform.forward;
            glow.transform.SetPositionAndRotation(key.GrabPoint + shaft * .027f, Quaternion.LookRotation(shaft + Vector3.up));
            BuilderUtil.SetRef(keepsake, "keyGlow", glow.gameObject);
        }

        private static GameObject PlaceShip(Transform parent, StringBuilder log)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.ShipPrefab);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ship.transform.SetParent(parent, false);
            // Seen through the clear pane to the right of the lens column from the fixed standing point.
            var start = new Vector3(-90f, SeaY, -54f);
            ship.transform.SetPositionAndRotation(start, Quaternion.LookRotation(ReefCentre - start));
            return ship;
        }

        /// <summary>Reef centre: 150 m out toward the sea window, on the ship's course (scene 9).</summary>
        public static readonly Vector3 ReefCentre = new Vector3(-148.5f, SeaY, -21f);

        /// <summary>Visible reef: the largest sea-rock outcrop (8 rocks), scaled up so it reads at 150 m (≈ 14 m across).</summary>
        private static GameObject PlaceReef(Transform parent, StringBuilder log)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.SeaRocksPrefab(Quest3ArtBuilder.SeaRocks[2]));
            GameObject reef;
            if (prefab != null)
            {
                reef = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                reef.transform.SetParent(parent, false);
            }
            else
            {
                reef = Prim(PrimitiveType.Sphere, parent, "ReefFallback", Vector3.zero, new Vector3(12f, 3f, 8f), Lit("M_ReefFallback", new Color(0.18f, 0.17f, 0.16f), 0.9f), false);
                log.AppendLine("WARNING: SeaRocks_C prefab missing; reef is a greybox mound");
            }
            reef.name = "Reef";
            reef.transform.SetPositionAndRotation(ReefCentre, Quaternion.Euler(0f, 20f, 0f));
            Bounds b = RendererBounds(reef);
            float width = Mathf.Max(b.size.x, b.size.z);
            if (width > 0.01f)
            {
                reef.transform.localScale *= ReefWidth / width;
            }
            // Rocks stand out of the water: lift the base so the top is ≥ 2.5 m above the sea.
            b = RendererBounds(reef);
            if (b.max.y < SeaY + 2.5f)
            {
                reef.transform.position += Vector3.up * (SeaY + 2.5f - b.max.y);
            }
            log.AppendLine($"reef at {reef.transform.position.ToString("F1")}, {ReefWidth:F0} m across");
            return reef;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.zero);
            }
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
            {
                b.Encapsulate(rs[i].bounds);
            }
            return b;
        }

        /// <summary>Reef width across, m (≈ 5° at 150 m: readable from the lamp room, smaller than the ship's turn).</summary>
        public const float ReefWidth = 14f;

        private static readonly string[] SpareLensNames = { "Prop_SpareLens_L", "Prop_SpareLens_M", "Prop_SpareLens_S" };
        private static readonly string[] LensSlotNames = { "LensSlot_L", "LensSlot_M", "LensSlot_S" };

        /// <summary>
        /// The three slots of the model's lens (all at the hole centre on the lens surface; turning with the lens). A missing
        /// slot is a warning: that piece can never be seated. The hole must face the door while the lens is unturned (it is
        /// turned at load by <see cref="LampPuzzleController"/>); a different place or height than
        /// <see cref="LampRoomLayout"/> says is a warning too.
        /// </summary>
        private static Transform[] FindLensSlots(Transform roomT, Transform lensPivot, StringBuilder log)
        {
            var slots = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                slots[i] = FindDeep(roomT, LensSlotNames[i]);
                if (slots[i] == null)
                {
                    log.AppendLine($"WARNING: [LampRoom] {LensSlotNames[i]} missing in the room model (lamp room v4): that lens piece cannot be seated");
                    continue;
                }
                Vector3 d = slots[i].position - lensPivot.position;
                float radius = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                if (Mathf.Abs(slots[i].position.y - LampRoomLayout.LensHoleHeight) > 0.05f || Mathf.Abs(radius - LampRoomLayout.LensHoleRadius) > 0.05f
                    || d.z < 0.99f * radius)
                {
                    log.AppendLine($"WARNING: [LampRoom] {LensSlotNames[i]} at {slots[i].position} but LampRoomLayout puts the hole {LampRoomLayout.LensHoleRadius} m from the axis, {LampRoomLayout.LensHoleHeight} m up, facing the door (+Z): update the layout");
                }
            }
            return slots;
        }

        /// <summary>
        /// One loose lens piece = the model's <c>Prop_SpareLens_*</c> node itself (pivot = the hole centre, so seating = taking
        /// the slot's pose): Grabbable, Free mode, Grip; replace the body collider with a sweep-only box.
        /// Returns the ghost too: a copy of its mesh in <paramref name="ghostMaterial"/> at the slot, inactive until
        /// a held piece nears it. A missing piece or slot gives a warning and a null Grabbable.
        /// </summary>
        private static Grabbable SpareLensPiece(Transform roomT, string pieceName, Transform slot, Material ghostMaterial,
            out Object ghost, StringBuilder log)
        {
            ghost = null;
            Transform piece = FindDeep(roomT, pieceName);
            if (piece == null)
            {
                log.AppendLine($"WARNING: [LampRoom] {pieceName} missing in the room model (lamp room v4): no loose lens piece");
                return null;
            }
            piece.gameObject.SetActive(true);
            foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
            Grabbable g = piece.gameObject.AddComponent<Grabbable>();
            SetGrab(g, GrabMode.Free, GrabButton.Grip, null);
            MeshFilter source = piece.GetComponent<MeshFilter>();
            if (source != null)
            {
                FurnitureColliders.HeldBox(g, source.sharedMesh.bounds);
            }
            if (slot == null || source == null)
            {
                if (source == null)
                {
                    log.AppendLine($"WARNING: [LampRoom] {pieceName} has no mesh: no ghost");
                }
                return g;
            }
            BuilderUtil.SetRef(g, "lensSlot", slot);
            var ghostGo = new GameObject("Ghost_" + pieceName);
            ghostGo.transform.SetParent(slot, false);
            ghostGo.transform.localPosition = Vector3.zero;
            ghostGo.transform.localRotation = Quaternion.identity;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(ghostGo.transform, false);
            // The piece's pivot is the slot's pose, so the same local pose (identity) shows the mesh as it will sit.
            Vector3 ps = piece.lossyScale;
            Vector3 ss = slot.lossyScale;
            visual.transform.localScale = new Vector3(ps.x / ss.x, ps.y / ss.y, ps.z / ss.z);
            visual.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var r = visual.AddComponent<MeshRenderer>();
            var mats = new Material[Mathf.Max(1, source.sharedMesh.subMeshCount)];
            for (int m = 0; m < mats.Length; m++)
            {
                mats[m] = ghostMaterial;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            // Frame check while the lens is unturned: the ghost disc must face the door like the hole (thin along Z) and be
            // centred on the hole; otherwise the model's piece frame and slot frame differ and the seat is wrong.
            Bounds b = r.bounds;
            if (b.size.z > 0.6f * Mathf.Min(b.size.x, b.size.y) || Vector3.Distance(b.center, slot.position) > 0.1f)
            {
                log.AppendLine($"WARNING: [LampRoom] {pieceName} at its slot is not a disc facing the door in the hole (bounds {b.size}, centre {b.center} vs slot {slot.position}): piece frame differs from {slot.name}");
            }
            ghostGo.SetActive(false);
            ghost = ghostGo;
            return g;
        }

        private static void SetGrab(Grabbable g, GrabMode mode, GrabButton button, Transform grabPoint, float slideTravelScaled = -1f, float extraReach = 0f)
        {
            var so = new SerializedObject(g);
            so.FindProperty("mode").enumValueIndex = (int)mode;
            so.FindProperty("button").enumValueIndex = (int)button;
            so.FindProperty("extraReach").floatValue = extraReach;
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

        /// <summary>The repair table model (0.6 × 0.5 m top, 0.74 m) with its top centred on <paramref name="top"/>, front toward the lens.</summary>
        private static GameObject PlaceTable(Transform parent, string name, Vector3 top)
        {
            // Old chipped wooden table (Quest3ArtBuilder.RepairTablePrefab, user request 2026-12-12); origin on the floor below.
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Quest3ArtBuilder.RepairTablePrefab);
            if (tablePrefab == null)
            {
                throw new System.InvalidOperationException($"Missing {Quest3ArtBuilder.RepairTablePrefab} (run Quest3ArtBuilder first).");
            }
            var table = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab);
            table.name = name;
            table.transform.SetParent(parent, false);
            table.transform.SetPositionAndRotation(new Vector3(top.x, top.y - 0.72f, top.z), Quaternion.Euler(0f, LampRoomLayout.YawTowardAxis(top), 0f));
            return table;
        }

        /// <summary>
        /// Turned-wood pedestal (Quest3ArtBuilder.PedestalPrefab; world look pass 2026-12-15, it replaces a cylinder under a
        /// flat box) with the top of its plate at <paramref name="top"/>: the 1 m model is scaled along Y to that height,
        /// one side of the plate square to the room's axis.
        /// </summary>
        private static void Pedestal(Transform parent, string name, Vector3 top)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Quest3ArtBuilder.PedestalPrefab);
            if (prefab == null)
            {
                throw new System.InvalidOperationException($"Missing {Quest3ArtBuilder.PedestalPrefab} (run Quest3ArtBuilder first).");
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(top.x, 0f, top.z),
                Quaternion.Euler(0f, LampRoomLayout.YawTowardAxis(top), 0f));
            go.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, top.y), 1f);
            // Hands rest on and slide along the turned shape itself (FurnitureColliders hand surface layer).
            MeshFilter lod0 = null;
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.name.EndsWith("_LOD0", System.StringComparison.Ordinal))
                {
                    lod0 = f;
                }
            }
            if (lod0 == null)
            {
                throw new System.InvalidOperationException($"{Quest3ArtBuilder.PedestalPrefab} has no _LOD0 mesh.");
            }
            FurnitureColliders.AddMeshSurface(lod0.transform, lod0.sharedMesh);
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

        /// <summary>Smallest mirror hit radius on the wick the lamp room is built with, m (playtest 2026-12-18).</summary>
        public const float MirrorHitRadiusMin = 0.10f;

        /// <summary>Look of the mirror task's light (02-gameplay.md §5 step 3, playtest 2026-12-18 "very hard to see").</summary>
        public const float SunShaftAlpha = 0.40f;
        public const float ReflectedBeamAlpha = 0.50f;
        public const float ReflectedBeamWidth = 0.055f;
        public const float ReflectedBeamLengthFade = 0.55f;
        public const string SoftSpotShader = "MyVrGame/SoftSpot";

        /// <summary>
        /// Mirror step only, in the built scene (no rebuild, the bake stays): the mirror goes on its two-axis mount
        /// (<see cref="GrabMode.Gimbal"/>), the hit radius is at least 10 cm, the reflected beam, the soft light spot,
        /// the aim halo and the dwell ring are created or updated and wired to <see cref="MirrorLightView"/>, and the
        /// finish pass re-tints the rays. Idempotent.
        /// </summary>
        public static string RefreshMirrorLight()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }
            try
            {
                Transform present = null;
                LampPuzzleController puzzle = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "Present")
                    {
                        present = root.transform;
                    }
                    if (puzzle == null)
                    {
                        puzzle = root.GetComponentInChildren<LampPuzzleController>(true);
                    }
                }
                if (present == null || puzzle == null || present.Find("Mirror") == null || present.Find("SunShaft") == null ||
                    present.Find("ReflectedBeam/Core") == null || present.Find("LightSpot") == null)
                {
                    throw new System.InvalidOperationException("LampRoom mirror task objects missing.");
                }
                var log = new StringBuilder();
                var mirrorGrab = present.Find("Mirror").GetComponent<Grabbable>();
                var grabSo = new SerializedObject(mirrorGrab);
                grabSo.FindProperty("mode").enumValueIndex = (int)GrabMode.Gimbal;
                grabSo.ApplyModifiedPropertiesWithoutUndo();
                PuzzleTuning tuning = ChapterAssetsBuilder.Load<PuzzleTuning>(ChapterAssetsBuilder.PuzzleTuningPath);
                if (tuning.Version < 8)
                {
                    // Mirror fields only (a full reset would also drop the other steps' tuned values).
                    var fresh = ScriptableObject.CreateInstance<PuzzleTuning>();
                    var from = new SerializedObject(fresh);
                    var to = new SerializedObject(tuning);
                    SerializedProperty it = from.GetIterator();
                    int copied = 0;
                    for (bool more = it.NextVisible(true); more; more = it.NextVisible(false))
                    {
                        if (it.name.StartsWith("mirror"))
                        {
                            to.CopyFromSerializedProperty(it);
                            copied++;
                        }
                    }
                    to.ApplyModifiedPropertiesWithoutUndo();
                    Object.DestroyImmediate(fresh);
                    tuning.MarkCurrentVersion();
                    EditorUtility.SetDirty(tuning);
                    log.AppendLine($"[LampRoom] PuzzleTuning: {copied} mirror fields set to the version 8 defaults");
                }
                InstallMirrorLight(present, puzzle, log);
                LampRoomFinishBuilder.FitSoftRays(present);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new System.InvalidOperationException("Unable to save the LampRoom mirror light refresh.");
                }
                log.AppendLine("LampRoom: mirror on its two-axis mount; beam, spot, aim halo and dwell ring refreshed; bake untouched.");
                return log.ToString();
            }
            finally
            {
                if (opened && !scene.isDirty)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        /// <summary>
        /// The light objects of the mirror step under <paramref name="present"/> (created when missing, otherwise
        /// updated in place) and the view that draws them, wired to <paramref name="puzzle"/>.
        /// </summary>
        private static void InstallMirrorLight(Transform present, LampPuzzleController puzzle, StringBuilder log)
        {
            PuzzleTuning tuning = ChapterAssetsBuilder.Load<PuzzleTuning>(ChapterAssetsBuilder.PuzzleTuningPath);
            Transform spot = present.Find("LightSpot");
            Renderer spotRenderer = spot.GetComponent<Renderer>();
            spotRenderer.sharedMaterial = SoftSpot("M_LightSpot", tuning.mirrorSpotCold, 0f, 0.6f);
            spotRenderer.shadowCastingMode = ShadowCastingMode.Off;
            spotRenderer.receiveShadows = false;
            spot.localScale = Vector3.one * tuning.mirrorSpotSize;

            Transform beam = present.Find("ReflectedBeam");
            Transform core = beam.Find("Core");
            core.localScale = new Vector3(ReflectedBeamWidth, 0.5f, ReflectedBeamWidth);
            PaintTaskRays(present.Find("SunShaft"), core);

            Renderer halo = LightMarker(present, "WickHalo", SoftSpot("M_WickHalo", new Color(1f, 0.80f, 0.35f, 0.45f), 0.55f, 0.5f), tuning.mirrorHaloSize);
            Renderer ring = LightMarker(present, "WickRing", SoftSpot("M_WickRing", new Color(1f, 0.86f, 0.50f, 0.95f), 0.62f, 0.2f), tuning.mirrorRingSize);

            MirrorLightView view = puzzle.GetComponent<MirrorLightView>();
            if (view == null)
            {
                view = puzzle.gameObject.AddComponent<MirrorLightView>();
            }
            BuilderUtil.SetRef(view, "spot", spotRenderer);
            BuilderUtil.SetRef(view, "beam", beam);
            BuilderUtil.SetRef(view, "halo", halo);
            BuilderUtil.SetRef(view, "ring", ring);
            BuilderUtil.SetRef(puzzle, "mirrorLight", view);

            // A ray no collider stops ends on the room's wall line, floor or ceiling (the visible room mesh's top).
            float ceiling = 3f;
            Transform room = FindDeep(present.root, "Room_Static");
            if (room == null)
            {
                foreach (GameObject root in present.gameObject.scene.GetRootGameObjects())
                {
                    room = FindDeep(root.transform, "Room_Static");
                    if (room != null)
                    {
                        break;
                    }
                }
            }
            if (room != null && room.GetComponent<Renderer>() != null)
            {
                ceiling = room.GetComponent<Renderer>().bounds.max.y;
            }
            var puzzleSo = new SerializedObject(puzzle);
            // The spot lands on what the player sees: the hand-surface colliders are the visible room mesh, table tops
            // and stands (the Default-layer room collider is a coarse walking proxy with an invisible lens column).
            puzzleSo.FindProperty("lightSurfaces").intValue = 1 << FurnitureColliders.EnsureLayer();
            puzzleSo.FindProperty("ceilingY").floatValue = ceiling;
            puzzleSo.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"[LampRoom] mirror light: spot {tuning.mirrorSpotSize:F2} m, beam {ReflectedBeamWidth:F3} m alpha {ReflectedBeamAlpha:F2}, shaft alpha {SunShaftAlpha:F2}, halo + dwell ring on the wick, ceiling {ceiling:F2} m");
        }

        private static Material SoftSpot(string name, Color color, float inner, float soft)
        {
            Material m = MaterialAsset(name, SoftSpotShader);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Inner", inner);
            m.SetFloat("_Soft", soft);
            m.SetFloat("_Arc", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A soft light marker, hidden until it is needed.</summary>
        private static Renderer LightMarker(Transform present, string name, Material material, float size)
        {
            Transform t = present.Find(name);
            if (t == null)
            {
                t = Prim(PrimitiveType.Quad, present, name, Vector3.zero, Vector3.one * size, material, false).transform;
            }
            t.localScale = Vector3.one * size;
            var r = t.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            t.gameObject.SetActive(false);
            return r;
        }

        /// <summary>Refresh the existing two puzzle rays, retaining their transforms and gameplay links.</summary>
        public static string RefreshTaskRays()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }
            try
            {
                Transform present = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "Present")
                    {
                        present = root.transform;
                        break;
                    }
                }
                if (present == null || present.Find("SunShaft") == null || present.Find("ReflectedBeam/Core") == null)
                {
                    throw new System.InvalidOperationException("LampRoom task ray objects missing.");
                }
                PaintTaskRays(present.Find("SunShaft"), present.Find("ReflectedBeam/Core"));
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new System.InvalidOperationException("Unable to save the LampRoom task ray finish.");
                }
                return "LampRoom: both optical cue rays use soft one-sided shells; control references retained.";
            }
            finally
            {
                if (opened && !scene.isDirty)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void PaintTaskRays(Transform shaft, Transform reflection)
        {
            const string shader = "MyVrGame/SoftRay";
            Mesh mesh = SoftRayMesh();
            Material incoming = MaterialAsset("M_SunShaft", shader);
            Material reflected = MaterialAsset("M_ReflectedBeam", shader);
            incoming.SetColor("_BaseColor", new Color(1f, 0.88f, 0.60f, SunShaftAlpha));
            reflected.SetColor("_BaseColor", new Color(1f, 0.90f, 0.65f, ReflectedBeamAlpha));
            incoming.SetFloat("_LengthFade", 0f);
            reflected.SetFloat("_LengthFade", ReflectedBeamLengthFade);
            shaft.GetComponent<MeshFilter>().sharedMesh = mesh;
            shaft.GetComponent<MeshRenderer>().sharedMaterial = incoming;
            reflection.GetComponent<MeshFilter>().sharedMesh = mesh;
            reflection.GetComponent<MeshRenderer>().sharedMaterial = reflected;
            shaft.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            reflection.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            EditorUtility.SetDirty(incoming);
            EditorUtility.SetDirty(reflected);
        }

        private static Mesh SoftRayMesh()
        {
            const int sides = 28;
            const string path = MaterialsDir + "/TaskRayShell.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
            {
                return mesh;
            }

            // Match the base Unity cylinder's radius and axis, but leave both ends open.
            var v = new Vector3[(sides + 1) * 2];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var tris = new int[sides * 6];
            for (int i = 0; i <= sides; i++)
            {
                float t = (float)i / sides;
                float a = t * Mathf.PI * 2f;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                int j = i * 2;
                v[j] = radial * 0.5f - Vector3.up;
                v[j + 1] = radial * 0.5f + Vector3.up;
                n[j] = n[j + 1] = radial;
                uv[j] = new Vector2(t, 0f);
                uv[j + 1] = new Vector2(t, 1f);
                if (i < sides)
                {
                    int k = i * 6;
                    tris[k] = j;
                    tris[k + 1] = j + 1;
                    tris[k + 2] = j + 2;
                    tris[k + 3] = j + 2;
                    tris[k + 4] = j + 1;
                    tris[k + 5] = j + 3;
                }
            }
            mesh = new Mesh { name = "TaskRayShell", vertices = v, normals = n, uv = uv, triangles = tris };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Radii of the beam's nested shells (outer first), as a fraction of the full cone: the stacked additive
        /// layers make the edge fall off softly instead of one hard polygon (art review 2026-12-15).</summary>
        public static readonly float[] BeamShells = { 1f, 0.55f };

        /// <summary>Open cones along +Z, one per <see cref="BeamShells"/>: the visible beam (40 m, 3 m radius at the far
        /// end), 32 sides each. Two shells only: every shell is a full-width additive layer when looking along the beam
        /// (overdraw on the tile GPU; measure on Quest).</summary>
        private static Mesh ConeMesh()
        {
            string path = MaterialsDir + "/BeamCone.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "BeamCone" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const int sides = 32;
            int per = sides * 2;
            var v = new Vector3[per * BeamShells.Length];
            var uv = new Vector2[v.Length];
            var tris = new int[sides * 6 * BeamShells.Length];
            for (int s = 0; s < BeamShells.Length; s++)
            {
                float r = BeamShells[s];
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    int b = s * per;
                    v[b + i] = new Vector3(Mathf.Cos(a) * 0.08f * r, Mathf.Sin(a) * 0.08f * r, 0.1f);
                    v[b + sides + i] = new Vector3(Mathf.Cos(a) * 3f * r, Mathf.Sin(a) * 3f * r, 40f);
                    uv[b + i] = new Vector2(0.5f, 0f);
                    uv[b + sides + i] = new Vector2(0.5f, 1f);
                    int n = (i + 1) % sides;
                    int k = (s * sides + i) * 6;
                    tris[k] = b + i; tris[k + 1] = b + sides + i; tris[k + 2] = b + n;
                    tris[k + 3] = b + n; tris[k + 4] = b + sides + i; tris[k + 5] = b + sides + n;
                }
            }
            mesh.Clear();
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Alpha fade along the beam (V = 0 at the lamp, 1 at 40 m): bright near the lens, gone in the distance.</summary>
        private static Texture2D BeamFade()
        {
            string path = MaterialsDir + "/BeamFade.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { name = "BeamFade" };
                AssetDatabase.CreateAsset(tex, path);
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[4 * 64];
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                byte a = (byte)Mathf.RoundToInt(255f * Mathf.Pow(1f - t, 1.6f));
                for (int x = 0; x < 4; x++)
                {
                    px[y * 4 + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            EditorUtility.SetDirty(tex);
            return tex;
        }
    }
}
