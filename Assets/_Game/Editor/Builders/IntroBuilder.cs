using System.Collections.Generic;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using MyVrGame.Story;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds <c>Intro</c> (scene 1, 16-scene-script.md; user decision 2026-12-12: a cut scene built in Unity, fixed
    /// third-person viewpoints joined by fades, not a 360° video): the father's WoodHouse at sunset on the open sea, the 3
    /// dark lighthouses on the horizon (random places, one nearest to the house) in front of the porch, the radio on the father's desk (no character figure: user decision 2026-12-12), the floor crack stages, and the <see cref="IntroDirector"/>. The three
    /// viewpoints are found from the model's own nodes and colliders (desk lamp, floor, crack) when the builder runs; the
    /// rig follows the seat on <c>Viewpoint</c>, which the director moves only while the screen is black. Idempotent.
    /// </summary>
    public static class IntroBuilder
    {
        public static readonly string ScenePath = SceneBuilder.ScenesDir + "/" + ChapterScenes.Intro + ".uni" + "ty";
        /// <summary>Materials of the removed greybox figure (deleted when found).</summary>
        private static readonly string[] FigureMaterials =
        {
            "Assets/_Game/Art/Materials/Chapter1/M_IntroFigureCloth.mat",
            "Assets/_Game/Art/Materials/Chapter1/M_IntroFigureSkin.mat",
        };
        public const string CutFadeChannelName = "CutFadeRequested";


        /// <summary>House frame (the WoodHouse prefab sits at the origin, yaw 0): porch and room floor height, m.</summary>
        public const float FloorY = 1.90f;
        /// <summary>Seated eye height above the floor (team sheet O9: camera on a chair at 1.2 m).</summary>
        public const float SeatedEye = 1.2f;
        /// <summary>Porch viewpoint: in front of the door, facing the sea (+Z, away from the room).</summary>
        public static readonly Vector3 PorchPoint = new Vector3(1.65f, FloorY, 2.9f);
        /// <summary>Inside the door sill (Quest3ArtBuilder.SillInsideLow): the room lies toward −Z from here.</summary>
        public static readonly Vector3 InsideDoor = new Vector3(1.64f, FloorY, 1.87f);

        /// <summary>Dark lighthouses seen from the porch (03-content.md §1 shot 1; user decision 2026-12-12: three at
        /// random places, one nearest to the house, the other two far from it): laid out by <see cref="LighthouseLayout"/>,
        /// seed <see cref="EditorLighthouseSeed"/> in the saved scene, a new random seed every time the scene loads
        /// (<see cref="LighthouseScatter"/>).</summary>
        private const int EditorLighthouseSeed = 0;

        public static FloatEventChannel CutFadeChannel() =>
            BuilderUtil.LoadOrCreate<FloatEventChannel>(ChapterAssetsBuilder.Channel(CutFadeChannelName));

        public static void Build(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Loaded after NewScene: a Single NewScene unloads unreferenced assets (SceneBuilder.BuildPersistent note).
            FloatEventChannel cutFade = CutFadeChannel();

            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            TimeOfDayBuilder.Install(sun, TimeOfDayBuilder.Sunset, log);
            WaterSurfaceBuilder.Build(scene, log);
            WaterSource water = Sea1Builder.InScene<WaterSource>(scene);
            var waterSo = new SerializedObject(water);
            waterSo.FindProperty("lane").FindPropertyRelative("enabled").boolValue = false;
            waterSo.ApplyModifiedPropertiesWithoutUndo();

            var world = new GameObject("World");
            GameObject house = Place(world.transform, Quest3ArtBuilder.WoodHousePrefab, Vector3.zero, 0f, "WoodHouse");
            var lighthouses = new GameObject("Lighthouses");
            lighthouses.transform.SetParent(world.transform, false);
            Vector3 lightOrigin = new Vector3(PorchPoint.x, 0f, PorchPoint.z);
            var bearings = new float[LighthouseLayout.Count];
            var spots = new Vector3[LighthouseLayout.Count];
            LighthouseLayout.Generate(EditorLighthouseSeed, lightOrigin, Vector3.forward, bearings, spots);
            for (int i = 0; i < LighthouseLayout.Count; i++)
            {
                Place(lighthouses.transform, ArtImportBuilder.BeaconPrefab, spots[i], bearings[i] + 180f, "Lighthouse_Dark_" + (i + 1));
            }
            LighthouseScatter scatter = lighthouses.AddComponent<LighthouseScatter>();
            var scatterSo = new SerializedObject(scatter);
            scatterSo.FindProperty("origin").vector3Value = lightOrigin;
            scatterSo.FindProperty("forward").vector3Value = Vector3.forward;
            scatterSo.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"intro: {LighthouseLayout.Count} lighthouses (random each load), editor layout {spots[0].ToString("F0")} (nearest, {Vector3.Distance(lightOrigin, spots[0]):F0} m), {spots[1].ToString("F0")}, {spots[2].ToString("F0")}");
            Physics.SyncTransforms();

            // Desk: the desk lamp's light node, then the desk top found by raycasts beside it.
            Transform lamp = LampRoomBuilder.FindDeep(house.transform, "WH_Desk_Lamp_Light");
            Vector3 lampPos = lamp != null ? lamp.position : InsideDoor + new Vector3(0f, 0.9f, -2f);
            Vector3 toRoom = Flat(InsideDoor - lampPos);
            Vector3 desk = FindDeskTop(lampPos, toRoom, out bool deskFound);
            log.AppendLine($"intro: desk lamp {(lamp != null ? "found" : "MISSING (fallback)")} at {lampPos:F2}, desk top {desk:F2} ({(deskFound ? "raycast" : "fallback 0.78 m")})");

            var actors = new GameObject("Actors");
            // No character figure (user decision 2026-12-12): the radio stays on the desk and speaks from there. The room
            // shot still looks at the spot in front of the desk, from the side.
            Vector3 standAt = new Vector3(desk.x, FloorY, desk.z) + toRoom * 0.42f;
            GameObject radio = Place(actors.transform, Quest3ArtBuilder.RadioPrefab, desk + Vector3.up * 0.005f, 0f, "Radio");
            radio.transform.rotation = Quaternion.LookRotation(toRoom, Vector3.up);
            for (int i = 0; i < FigureMaterials.Length; i++)
            {
                if (AssetDatabase.DeleteAsset(FigureMaterials[i]))
                {
                    log.AppendLine($"deleted {FigureMaterials[i]} (the intro has no figure)");
                }
            }
            AudioSource voice = ChapterAssetsBuilder.Source(radio.transform, "FatherVoice", null, true, minDistance: 0.5f, maxDistance: 10f);

            // The house collider is its LOD2 shell without furniture: a viewpoint checked against it alone landed inside a
            // bookshelf on the Quest (2026-12-12). Check against every visible LOD0 mesh, then remove these colliders.
            List<MeshCollider> probes = AddViewpointProbes(house.transform);
            Physics.SyncTransforms(); // the radio moved after the first sync
            // Viewpoints: porch (sea), room (1.7 m off the desk front, from the side), crack.
            Vector3 roomEye = FindViewpoint(standAt, toRoom, 1.7f, new[] { 55f, -55f, 75f, -75f, 35f, -35f, 0f, 100f, -100f, 125f, -125f },
                out float roomTurn, out bool roomFound);
            Vector3 crackCentre = CrackCentre(house.transform);
            Vector3 crackEye = FindViewpoint(crackCentre, Flat(roomEye - crackCentre), 1.5f, new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f, 180f },
                out _, out bool crackFound);
            bool porchClear = SeatClear(new Vector3(PorchPoint.x, FloorY + SeatedEye, PorchPoint.z));
            for (int i = 0; i < probes.Count; i++)
            {
                Object.DestroyImmediate(probes[i]);
            }
            Physics.SyncTransforms();
            if (!roomFound || !crackFound || !porchClear)
            {
                throw new System.InvalidOperationException($"intro: no clear viewpoint (room {roomFound}, crack {crackFound}, porch {porchClear}) against {probes.Count} LOD0 meshes: move the shots by hand.");
            }
            log.AppendLine($"intro: viewpoints checked against {probes.Count} LOD0 meshes (furniture included), seated body 0.25 m clear");
            var shots = new GameObject("Shots");
            Transform porch = Pose(shots.transform, "Shot_Porch", PorchPoint, Vector3.forward);
            Transform room = Pose(shots.transform, "Shot_Room", roomEye, Flat(standAt - roomEye));
            Transform crack = Pose(shots.transform, "Shot_Crack", crackEye, Flat(crackCentre - crackEye));
            log.AppendLine($"intro: viewpoints porch {porch.position:F2}, room {room.position:F2} ({roomTurn:F0}° off the desk front), crack {crack.position:F2} → crack {crackCentre:F2}");

            var viewpoint = new GameObject("Viewpoint");
            viewpoint.transform.SetPositionAndRotation(porch.position, porch.rotation);
            BoatSeat seat = viewpoint.AddComponent<BoatSeat>();
            BuilderUtil.SetRef(seat, "anchor", ChapterAssetsBuilder.Load<BoatSeatAnchor>(RigBuilder.SeatAnchorPath));
            BuilderUtil.SetRef(seat, "boat", viewpoint.transform);
            var seatSo = new SerializedObject(seat);
            seatSo.FindProperty("waterLevel").floatValue = FloorY;
            seatSo.FindProperty("eyeHeightAboveWater").floatValue = SeatedEye;
            seatSo.ApplyModifiedPropertiesWithoutUndo();

            var logic = new GameObject("Logic");
            AudioSource music = ChapterAssetsBuilder.Source(logic.transform, "Music", ChapterAssetsBuilder.Clip("Music_Intro"), false, volume: 0.6f);
            AudioSource ambience = ChapterAssetsBuilder.Source(logic.transform, "Ambience", ChapterAssetsBuilder.Clip("SFX_IntroAmbience"), false, true, volume: 0.4f);
            AudioSource sfx = ChapterAssetsBuilder.Source(logic.transform, "Sfx", null, false, volume: 0.6f);
            IntroDirector director = logic.AddComponent<IntroDirector>();
            BuilderUtil.SetRef(director, "cutFadeRequested", cutFade);
            BuilderUtil.SetRef(director, "finished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.IntroFinished));
            BuilderUtil.SetRef(director, "hapticRequested", ChapterAssetsBuilder.Load<HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested")));
            BuilderUtil.SetRef(director, "pauseChanged", ChapterAssetsBuilder.Load<BoolEventChannel>(RigBuilder.Channel("PauseChanged")));
            BuilderUtil.SetRef(director, "viewpoint", viewpoint.transform);
            BuilderUtil.SetRef(director, "shotRoom", room);
            BuilderUtil.SetRef(director, "shotCrack", crack);
            BuilderUtil.SetRef(director, "music", music);
            BuilderUtil.SetRef(director, "ambience", ambience);
            BuilderUtil.SetRef(director, "voice", voice);
            BuilderUtil.SetRef(director, "sfx", sfx);
            BuilderUtil.SetRef(director, "radioClick", ChapterAssetsBuilder.Clip("SFX_RadioClick"));
            BuilderUtil.SetRef(director, "radioStatic", ChapterAssetsBuilder.Clip("SFX_RadioStatic_Intro"));
            BuilderUtil.SetRef(director, "woodCrack", ChapterAssetsBuilder.Clip("SFX_WoodCrack"));
            BuilderUtil.SetRef(director, "jumpThud", ChapterAssetsBuilder.Clip("SFX_JumpThud"));
            var dso = new SerializedObject(director);
            SerializedProperty lines = dso.FindProperty("lines");
            string[] lineClips = { "VO_Intro_01", "VO_Intro_02", "VO_Intro_03" };
            lines.arraySize = lineClips.Length;
            for (int i = 0; i < lineClips.Length; i++)
            {
                lines.GetArrayElementAtIndex(i).objectReferenceValue = ChapterAssetsBuilder.CutSceneVoice(lineClips[i]);
            }
            // Subtitles of the 3 lines (English, the recorded language; 06-ui-ux.md Subtitles).
            SerializedProperty texts = dso.FindProperty("lineTexts");
            string[] lineIds = { "intro.1", "intro.2", "intro.3" };
            var table = AssetDatabase.LoadAssetAtPath<MyVrGame.Radio.RadioLineTable>(ChapterAssetsBuilder.LinesAsset);
            texts.arraySize = lineIds.Length;
            for (int i = 0; i < lineIds.Length; i++)
            {
                int e = table != null ? table.Find(lineIds[i]) : -1;
                texts.GetArrayElementAtIndex(i).stringValue = e >= 0 ? MyVrGame.Radio.FatherRadio.SubtitleText(table.Entry(e), 0) : "";
            }
            dso.FindProperty("subtitleRequested").objectReferenceValue = MenuBuilder.SubtitleChannel();
            SerializedProperty stages = dso.FindProperty("crackStages");
            stages.arraySize = Quest3ArtBuilder.FloorCrackStages.Length;
            for (int i = 0; i < Quest3ArtBuilder.FloorCrackStages.Length; i++)
            {
                Transform stage = LampRoomBuilder.FindDeep(house.transform, Quest3ArtBuilder.FloorCrackStages[i]);
                stages.GetArrayElementAtIndex(i).objectReferenceValue = stage != null ? stage.gameObject : null;
            }
            dso.ApplyModifiedPropertiesWithoutUndo();

            var views = new GameObject("CaptureViews");
            View(views.transform, "Intro_Porch", porch);
            View(views.transform, "Intro_Room", room);
            View(views.transform, "Intro_Crack", crack);

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: cut scene intro (WoodHouse, {LighthouseLayout.Count} dark lighthouses, radio on the desk, crack stages, IntroDirector {ChapterTimelines.IntroSeconds:F0} s)");
        }

        private static GameObject Place(Transform parent, string prefabPath, Vector3 position, float yaw, string name)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(prefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        /// <summary>
        /// A desk-height surface (0.6–0.95 m above the floor) beside the desk lamp, nearest the room, found by raycasting
        /// down on a 5 cm grid within 0.6 m of the lamp; 0.78 m above the floor in front of the lamp when none is hit.
        /// </summary>
        private static Vector3 FindDeskTop(Vector3 lampPos, Vector3 toRoom, out bool found)
        {
            Vector3 best = Vector3.zero;
            float bestScore = float.MaxValue;
            found = false;
            for (float x = -0.6f; x <= 0.6f; x += 0.05f)
            {
                for (float z = -0.6f; z <= 0.6f; z += 0.05f)
                {
                    var origin = new Vector3(lampPos.x + x, FloorY + 1.4f, lampPos.z + z);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1.6f))
                    {
                        continue;
                    }
                    float h = hit.point.y - FloorY;
                    float side = Vector3.Dot(Flat(hit.point - lampPos), toRoom);
                    float d = new Vector2(x, z).magnitude;
                    if (h < 0.6f || h > 0.95f || d < 0.15f || hit.normal.y < 0.95f)
                    {
                        continue;
                    }
                    // Near the lamp, on its room side.
                    float score = d - 0.3f * side;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = hit.point;
                        found = true;
                    }
                }
            }
            if (!found)
            {
                best = new Vector3(lampPos.x, FloorY + 0.78f, lampPos.z) + toRoom * 0.25f;
            }
            return best;
        }

        /// <summary>
        /// Eye point <paramref name="distance"/> from <paramref name="target"/>, along <paramref name="baseDir"/> turned by
        /// the first angle whose spot has floor under it, room for a seated head and a clear sight line to the target.
        /// </summary>
        private static Vector3 FindViewpoint(Vector3 target, Vector3 baseDir, float distance, float[] turns, out float turn, out bool found)
        {
            Vector3 look = new Vector3(target.x, FloorY + 1.0f, target.z);
            // World look pass 2026-12-15: the preferred distance first, then a little farther and nearer, so a clear
            // spot is found before falling back to one with furniture in the face.
            foreach (float d in new[] { distance, distance * 1.18f, distance * 0.82f })
            {
                for (int i = 0; i < turns.Length; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, turns[i], 0f) * baseDir;
                    Vector3 eye = new Vector3(target.x, FloorY + SeatedEye, target.z) + dir * d;
                    bool floor = Physics.Raycast(eye, Vector3.down, out RaycastHit hit, SeatedEye + 0.3f) &&
                                 Mathf.Abs(hit.point.y - FloorY) < 0.15f;
                    bool sight = !Physics.Linecast(eye, look);
                    if (floor && SeatClear(eye) && ViewClear(eye, look) && sight)
                    {
                        turn = turns[i];
                        found = true;
                        return new Vector3(eye.x, FloorY, eye.z);
                    }
                }
            }
            turn = turns[0];
            found = false;
            Vector3 fallback = target + Quaternion.Euler(0f, turns[0], 0f) * baseDir * distance;
            return new Vector3(fallback.x, FloorY, fallback.z);
        }

        /// <summary>
        /// Room for a seated viewer at <paramref name="eye"/>: a 0.25 m capsule from 0.45 m above the floor up to 0.1 m
        /// over the eye (head, chest, knees), plus nothing within <see cref="EyeClearance"/> of the eye (04-art-direction.md
        /// "World scale": in VR an object that close reads as touching the face and fills a third of the view).
        /// </summary>
        private static bool SeatClear(Vector3 eye)
        {
            Vector3 low = new Vector3(eye.x, FloorY + 0.45f, eye.z);
            Vector3 high = eye + Vector3.up * 0.1f;
            return !Physics.CheckCapsule(low, high, 0.25f) && !Physics.CheckSphere(eye, EyeClearance);
        }

        /// <summary>Clear 0.9 m ahead of the eye toward <paramref name="look"/>, 0.4 m around the line (no pillar or
        /// shelf framing a third of the shot, art review 2026-12-15 Intro_Room).</summary>
        private static bool ViewClear(Vector3 eye, Vector3 look)
        {
            Vector3 dir = look - eye;
            return dir.sqrMagnitude < 1e-6f || !Physics.SphereCast(eye, 0.4f, dir.normalized, out _, 0.9f);
        }

        /// <summary>Nothing within this distance of a viewpoint's eye, m. 0.6 (art bible minimum 0.5; 0.7 leaves no room shot): at 0.5 the room
        /// shot still had a wall filling half the frame at arm's length (art review 2026-12-15, after-captures).</summary>
        public const float EyeClearance = 0.6f;

        /// <summary>
        /// Temporary MeshColliders on every visible LOD0 (or non-LOD) mesh of <paramref name="root"/> that has none, so
        /// viewpoint checks see furniture; the caller destroys them before the scene is saved.
        /// </summary>
        private static List<MeshCollider> AddViewpointProbes(Transform root)
        {
            var skip = new HashSet<Renderer>();
            foreach (LODGroup group in root.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = group.GetLODs();
                for (int l = 1; l < lods.Length; l++)
                {
                    foreach (Renderer r in lods[l].renderers)
                    {
                        if (r != null)
                        {
                            skip.Add(r);
                        }
                    }
                }
            }
            var added = new List<MeshCollider>();
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || r == null || !r.enabled || skip.Contains(r) || mf.GetComponent<Collider>() != null)
                {
                    continue;
                }
                MeshCollider c = mf.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = mf.sharedMesh;
                added.Add(c);
            }
            return added;
        }

        private static Vector3 CrackCentre(Transform house)
        {
            Transform stage = LampRoomBuilder.FindDeep(house, Quest3ArtBuilder.FloorCrackStages[0]);
            if (stage == null)
            {
                return InsideDoor + Vector3.back * 1.2f;
            }
            Renderer r = stage.GetComponentInChildren<Renderer>(true);
            Vector3 c = r != null ? r.bounds.center : stage.position;
            return new Vector3(c.x, FloorY, c.z);
        }

        private static Transform Pose(Transform parent, string name, Vector3 floorPoint, Vector3 forward)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(floorPoint, Quaternion.LookRotation(Flat(forward), Vector3.up));
            return go.transform;
        }

        private static void View(Transform parent, string name, Transform shot)
        {
            var go = new GameObject("CaptureView_" + name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(shot.position + Vector3.up * SeatedEye, shot.rotation);
        }
    }
}
