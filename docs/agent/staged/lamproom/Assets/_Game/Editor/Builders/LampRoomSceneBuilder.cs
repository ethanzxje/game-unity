using System.Collections.Generic;
using System.Text;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using MyVrGame.LampRoom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds the <c>LampRoom</c> content scene (lighthouse lamp room interior, entered from the dock through
    /// <see cref="GameFlow.EnterLampRoom"/>) from the art prefab <see cref="PrefabPath"/>: room at the origin (room
    /// centre on the floor, door +Z), <see cref="LampRoomLens"/> on Lens_Pivot (+ Crank_Pivot), <see cref="LampRoomDoor"/>
    /// on Door_Pivot, a <see cref="PlayerSpawnPoint"/> on Spawn_Point facing the lens, a realtime beacon light under
    /// Beacon (turns with the lens), and a bake-ready Quest lighting setup (static room, Baked Indirect, light probes,
    /// one baked reflection probe; the bake itself is <see cref="Bake"/>, run on demand). Idempotent: recreated from
    /// scratch every run. Missing prefab: logs and skips (no throw). Content scene: no camera, no rig.
    /// Called from <see cref="SceneBuilder.BuildAll"/>.
    /// </summary>
    public static class LampRoomSceneBuilder
    {
        public const string PrefabPath = SceneBuilder.CodeRoot + "/Prefabs/Art/LampRoom_Interior.prefab";
        public static readonly string ScenePath = SceneBuilder.ScenesDir + "/" + GameFlow.LampRoomScene + ".uni" + "ty";
        public const string LightingDir = SceneBuilder.CodeRoot + "/Data/Lighting";
        public const string LightingSettingsPath = LightingDir + "/LampRoom.lighting";
        public const string BeaconLitChannel = "BeaconLit";

        // Child names in the art prefab (modeler's README).
        public const string SpawnName = "Spawn_Point";
        public const string LensName = "Lens_Pivot";
        public const string DoorName = "Door_Pivot";
        public const string CrankName = "Crank_Pivot";
        public const string BeaconName = "Beacon";
        public const string MusicBoxSocketName = "MusicBox_Socket";
        public const string RoomStaticName = "Room_Static";
        public const string WindowGlassName = "Window_Glass";

        /// <summary>Inner room radius (m): 3.6 m diameter.</summary>
        public const float RoomRadius = 1.8f;

        /// <summary>Fallback spawn when the prefab has none: inside the door (+Z), facing the lens.</summary>
        public static readonly Vector3 FallbackSpawn = new Vector3(0f, 0f, 1.25f);

        /// <summary>Virtual eye height above Spawn_Point (m); open question in the README (seated game).</summary>
        public const float SpawnEyeHeight = 1.6f;

        /// <summary>Lamp glass amber (04-art-direction.md).</summary>
        public static readonly Color Amber = new Color32(0xF2, 0xA5, 0x41, 0xFF);

        /// <summary>Beacon light range (m): reaches the wall and dome of the 3.6 m room, not much further.</summary>
        public const float BeaconRange = 4.5f;

        /// <summary>Beacon light intensity when fully lit.</summary>
        public const float BeaconIntensity = 2f;

        /// <summary>Build the scene; appends one summary line (or a SKIP / WARNING line) to <paramref name="log"/>.</summary>
        public static void Build(StringBuilder log)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                string msg = $"SKIP scene {GameFlow.LampRoomScene}: {PrefabPath} not found (art import not done yet).";
                Debug.LogWarning("LampRoomSceneBuilder: " + msg);
                log.AppendLine(msg);
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Loaded after NewScene: a Single NewScene unloads unreferenced assets (see SceneBuilder.BuildPersistent).
            var beaconLit = BuilderUtil.LoadOrCreate<BoolEventChannel>(RigBuilder.Channel(BeaconLitChannel));
            var spawnAnchor = BuilderUtil.LoadOrCreate<PlayerSpawnAnchor>(RigBuilder.SpawnAnchorPath);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            room.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var warnings = new List<string>();

            Transform lens = Find(room.transform, LensName, warnings);
            Transform crank = Find(room.transform, CrankName, warnings);
            Transform door = Find(room.transform, DoorName, warnings);
            Transform beacon = Find(room.transform, BeaconName, warnings);
            Find(room.transform, MusicBoxSocketName, warnings);

            // Moving parts must not be static (static batching would freeze them in place).
            ClearStatic(lens);
            ClearStatic(crank);
            ClearStatic(door);
            if (lens != null)
            {
                LampRoomLens lensDriver = lens.gameObject.AddComponent<LampRoomLens>();
                if (crank != null)
                {
                    BuilderUtil.SetRef(lensDriver, "crank", crank);
                }
                BuilderUtil.SetRef(lensDriver, "beaconLit", beaconLit);
                MakeKinematicIfColliders(lens.gameObject);
            }
            if (door != null)
            {
                door.gameObject.AddComponent<LampRoomDoor>();
                MakeKinematicIfColliders(door.gameObject);
            }
            BuildSpawn(room.transform, lens, spawnAnchor, warnings, out Transform spawn);
            if (beacon != null)
            {
                BuildBeaconLight(beacon, beaconLit);
            }

            MarkStatic(room.transform, RoomStaticName, true, warnings);
            MarkStatic(room.transform, WindowGlassName, false, warnings);
            BuildLighting();
            BuildCaptureView(spawn, lens);

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            EnsureInBuildList(ScenePath);
            log.AppendLine($"scene {ScenePath}: {PrefabPath}, lens/crank, door, spawn, beacon light, Quest lighting " +
                           "(bake: LampRoomSceneBuilder.Bake), CaptureView_LampRoom");
            foreach (string w in warnings)
            {
                Debug.LogWarning("LampRoomSceneBuilder: " + w);
                log.AppendLine("WARNING " + w);
            }
        }

        /// <summary>
        /// Bake the lamp room lightmaps, light probes and reflection probe (slow; on demand, not part of BuildAll):
        /// <c>unity command script eval --code 'return MyVrGame.EditorTools.Builders.LampRoomSceneBuilder.Bake();'</c>.
        /// </summary>
        public static string Bake()
        {
            BuilderUtil.RefuseDirtyScenes();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                return $"SKIP bake: {ScenePath} not built yet.";
            }
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            bool ok = Lightmapping.Bake();
            EditorSceneManager.SaveScene(scene);
            return ok ? $"baked {ScenePath}" : $"bake of {ScenePath} failed or was cancelled (see the console).";
        }

        private static void BuildSpawn(Transform room, Transform lens, PlayerSpawnAnchor anchor, List<string> warnings,
            out Transform spawn)
        {
            spawn = Find(room, SpawnName, warnings);
            if (spawn == null)
            {
                var go = new GameObject(SpawnName + "_Fallback");
                go.transform.SetPositionAndRotation(FallbackSpawn, Quaternion.Euler(0f, 180f, 0f));
                spawn = go.transform;
                warnings.Add($"{SpawnName} missing: fallback spawn at {FallbackSpawn} (inside the door).");
            }
            PlayerSpawnPoint point = spawn.gameObject.AddComponent<PlayerSpawnPoint>();
            BuilderUtil.SetRef(point, "anchor", anchor);
            SetFloat(point, "eyeHeight", SpawnEyeHeight);
            if (lens != null)
            {
                // Face the lens whatever the modeler's spawn rotation is.
                BuilderUtil.SetRef(point, "lookAt", lens);
            }
        }

        private static void BuildBeaconLight(Transform beacon, BoolEventChannel beaconLit)
        {
            // Reuse a light the modeler may have put under Beacon; otherwise add one at its centre.
            Light light = beacon.GetComponentInChildren<Light>(true);
            if (light == null)
            {
                var lightGo = new GameObject("BeaconLight");
                lightGo.transform.SetParent(beacon, false);
                light = lightGo.AddComponent<Light>();
            }
            GameObject go = light.gameObject;
            light.type = LightType.Point;
            light.color = Amber;
            light.range = BeaconRange;
            light.intensity = BeaconIntensity;
            // Realtime: it turns with the lens and ramps; no shadows (Quest budget, 09-performance.md).
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.shadows = LightShadows.None;
            BeaconLight driver = go.AddComponent<BeaconLight>();
            BuilderUtil.SetRef(driver, "beaconLit", beaconLit);
            SetFloat(driver, "litIntensity", BeaconIntensity);
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{property}'.");
            }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ClearStatic(Transform pivot)
        {
            if (pivot == null)
            {
                return;
            }
            foreach (Transform c in pivot.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
            }
        }

        /// <summary>
        /// Quest-friendly, bake-ready lighting: one Mixed sun (Baked Indirect, no shadows), trilight ambient, light
        /// probes for the moving lens / door / props, one baked box-projected reflection probe for the glass and brass.
        /// </summary>
        private static void BuildLighting()
        {
            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1f;
            sun.shadows = LightShadows.None;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sunGo.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = RowingPoolBuilder.SkyLavender;
            RenderSettings.ambientEquatorColor = RowingPoolBuilder.SkyPeach;
            RenderSettings.ambientGroundColor = RowingPoolBuilder.Limestone * 0.5f;

            Lightmapping.lightingSettings = LoadOrCreateLightingSettings();

            var probesGo = new GameObject("LightProbes");
            LightProbeGroup probes = probesGo.AddComponent<LightProbeGroup>();
            var positions = new List<Vector3>();
            float[] heights = { 0.3f, 1.5f, 2.8f };
            const int ring = 8;
            float r = RoomRadius - 0.35f;
            foreach (float h in heights)
            {
                for (int i = 0; i < ring; i++)
                {
                    float a = i * Mathf.PI * 2f / ring;
                    positions.Add(new Vector3(Mathf.Sin(a) * r, h, Mathf.Cos(a) * r));
                }
            }
            positions.Add(new Vector3(0f, 3.3f, 0f));
            probes.probePositions = positions.ToArray();

            var reflGo = new GameObject("ReflectionProbe");
            reflGo.transform.position = new Vector3(0f, 1.6f, 0f);
            ReflectionProbe refl = reflGo.AddComponent<ReflectionProbe>();
            refl.mode = ReflectionProbeMode.Baked;
            refl.size = new Vector3(RoomRadius * 2f + 0.2f, 3.7f, RoomRadius * 2f + 0.2f);
            refl.center = new Vector3(0f, 0.25f, 0f);
            refl.boxProjection = true;
            refl.resolution = 128;
            refl.hdr = false;
        }

        private static LightingSettings LoadOrCreateLightingSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (settings == null)
            {
                BuilderUtil.EnsureFolder(LightingDir);
                settings = new LightingSettings { name = "LampRoom" };
                AssetDatabase.CreateAsset(settings, LightingSettingsPath);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.lightmapResolution = 12f;
            settings.lightmapMaxSize = 1024;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.autoGenerate = false;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void BuildCaptureView(Transform spawn, Transform lens)
        {
            var views = new GameObject("CaptureViews");
            var view = new GameObject("CaptureView_LampRoom");
            view.transform.SetParent(views.transform, false);
            Vector3 eye = spawn.position + Vector3.up * SpawnEyeHeight;
            Vector3 target = lens != null ? lens.position + Vector3.up * 1.5f : Vector3.up * 1.6f;
            Vector3 dir = target - eye;
            view.transform.SetPositionAndRotation(eye,
                dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity);
        }

        /// <summary>
        /// Static flags on <paramref name="name"/> and its children: lightmapped (ContributeGI), batched, in the
        /// reflection probe; opaque geometry also occludes.
        /// </summary>
        private static void MarkStatic(Transform room, string name, bool opaque, List<string> warnings)
        {
            Transform t = Find(room, name, warnings);
            if (t == null)
            {
                return;
            }
            StaticEditorFlags flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                      StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic;
            if (opaque)
            {
                flags |= StaticEditorFlags.OccluderStatic;
            }
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(c.gameObject, flags);
            }
        }

        /// <summary>A moving pivot with colliders below it gets a kinematic body (moving static colliders is costly).</summary>
        private static void MakeKinematicIfColliders(GameObject pivot)
        {
            if (pivot.GetComponentInChildren<Collider>(true) == null || pivot.GetComponent<Rigidbody>() != null)
            {
                return;
            }
            Rigidbody body = pivot.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
        }

        private static Transform Find(Transform root, string name, List<string> warnings)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            warnings.Add($"{PrefabPath} has no child '{name}'.");
            return null;
        }

        /// <summary>Add <paramref name="path"/> to the build list (enabled) when missing; SceneBuilder rewrites the list after.</summary>
        private static void EnsureInBuildList(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == path)
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes;
                    }
                    return;
                }
            }
            var list = new List<EditorBuildSettingsScene>(scenes) { new EditorBuildSettingsScene(path, true) };
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
