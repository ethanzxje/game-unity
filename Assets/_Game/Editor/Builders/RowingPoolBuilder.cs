using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds the <c>RowingPool</c> content scene (08-architecture.md "Scenes"): sun, capture views V1–V5 (04-art-direction.md), then the water (<see cref="WaterSurfaceBuilder"/>, track B)
    /// and the boat (<see cref="BoatBuilder"/>, track A). Idempotent: recreated from scratch each run.
    /// Content scene: no camera, no rig (those live in the persistent scene).
    /// </summary>
    public static class RowingPoolBuilder
    {
        public static readonly string ScenePath = SceneBuilder.ScenesDir + "/" + RowingPoolLayout.SceneName + ".uni" + "ty";
        public const string MaterialsDir = SceneBuilder.CodeRoot + "/Art/Materials";

        // 04-art-direction.md palette.
        public static readonly Color Limestone = new Color32(0xCF, 0xCB, 0xC0, 0xFF);
        public static readonly Color Amber = new Color32(0xF2, 0xA5, 0x41, 0xFF);
        public static readonly Color SkyPeach = new Color32(0xF6, 0xC9, 0xA8, 0xFF);
        public static readonly Color SkyLavender = new Color32(0xB9, 0xA9, 0xD3, 0xFF);
        public static readonly Color WaterDeep = new Color32(0x1F, 0x5C, 0x5E, 0xFF);

        /// <summary>Time-of-day preset of this scene.</summary>
        public const string ScenePreset = TimeOfDayBuilder.Sunset;

        public static void Build(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            // Sun, sky, fog, ambient and the environment reflection come from the scene's time-of-day preset
            // (RowingPool uses RowingGame's Sunset since 2026-12-12; its sun stays in the west like RowingPoolLayout.SunEuler).
            TimeOfDayBuilder.BuildPresets(log);
            // The sandbox also carries the night sky props, so every RowingGame look can be previewed here
            // (TimeOfDayBuilder.Preview).
            TimeOfDayBuilder.Install(sun, ScenePreset, log, nightSky: true);

            BuildCaptureViews();

            WaterSurfaceBuilder.Build(scene, log);
            BoatBuilder.Build(scene, log);
            OarFeedbackBuilder.Build(scene, log);
            // No procedural karst towers (user 2026-12-12: only models the user imported from Blender files in the
            // scene); the world reflection below then bakes the sky only.
            BuildLandmarks(log);

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            TimeOfDayBuilder.BakeReflections(scene, sun, ScenePreset, log);
            KarstPlaceholderBuilder.BuildReflection(scene, log);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: sun, views V1-V5, landmarks WoodHouse + Ship1 (no procedural dressing)");
        }

        private static void BuildCaptureViews()
        {
            float eye = RowingPoolLayout.WaterLevel + RowingPoolLayout.EyeHeight;
            Vector3 start = RowingPoolLayout.BoatStart;
            var views = new GameObject("CaptureViews");
            // V1 forward: seated eye at the boat start, looking ahead along the boat.
            View(views, "V1_Forward", new Vector3(start.x, eye, start.z), Quaternion.Euler(0f, RowingPoolLayout.BoatStartYaw, 0f));
            // V2 over the side: looking down 45° over the right gunwale.
            View(views, "V2_OverSide", new Vector3(start.x + 0.3f, eye, start.z), Quaternion.Euler(45f, 90f, 0f));
            // V3 current lane: 10 m before the lane's ramp edge, looking at it.
            float laneEdge = RowingPoolLayout.CurrentLaneZ - RowingPoolLayout.CurrentCoreHalfWidth - RowingPoolLayout.CurrentRampWidth;
            View(views, "V3_CurrentLane", new Vector3(0f, eye, laneEdge - 10f), Quaternion.Euler(5f, 0f, 0f));
            // V4 low sun: facing the sun (west) across open water.
            View(views, "V4_LowSun", new Vector3(0f, eye, -10f), Quaternion.Euler(0f, RowingPoolLayout.SunEuler.y + 180f, 0f));
            // V5 shore / rock: 3 m from the rock wall's face, looking at the waterline.
            View(views, "V5_Shore", new Vector3(RowingPoolLayout.RockWallFaceX - 3f, eye, RowingPoolLayout.RockWallCenter.z),
                Quaternion.Euler(10f, 90f, 0f));
        }

        /// <summary>
        /// The house and the moored sailboat (<see cref="RowingPoolLayout"/>). Batching-static only: not
        /// ReflectionProbeStatic, because the box-projected world cubemap assumes geometry at its 150 m walls and would
        /// put their reflection in the wrong place.
        /// </summary>
        private static void BuildLandmarks(StringBuilder log)
        {
            var parent = new GameObject("Landmarks");
            Landmark(parent, Quest3ArtBuilder.WoodHousePrefab, RowingPoolLayout.WoodHousePosition, RowingPoolLayout.WoodHouseYaw, log);
            Landmark(parent, Quest3ArtBuilder.ShipPrefab, RowingPoolLayout.ShipPosition, RowingPoolLayout.ShipYaw, log);
        }

        private static void Landmark(GameObject parent, string prefabPath, Vector3 position, float yaw, StringBuilder log)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new System.InvalidOperationException($"Missing {prefabPath} (run ArtImportBuilder first).");
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent.transform, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (!IsMovablePart(t.name))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }
            log.AppendLine($"[RowingPool] landmark {go.name} at {position.ToString("F1")} yaw {yaw:F0}");
        }

        /// <summary>
        /// Parts gameplay will move (door hinge, floor stages that break and fall, ship boom and rudder): a
        /// static-batched renderer would stay behind while its collider moves.
        /// </summary>
        private static bool IsMovablePart(string name) =>
            name.StartsWith("WH_Door", System.StringComparison.Ordinal) ||
            name.StartsWith("WH_Floor_Panel", System.StringComparison.Ordinal) ||
            name.StartsWith("FC_", System.StringComparison.Ordinal) ||
            name.StartsWith("SH_Boom", System.StringComparison.Ordinal) ||
            name.StartsWith("SH_Rudder", System.StringComparison.Ordinal);

        private static void View(GameObject parent, string name, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("CaptureView_" + name);
            go.transform.SetParent(parent.transform, false);
            go.transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>URP Lit material at <c>Art/Materials/&lt;name&gt;.mat</c> (created when missing, values reapplied).</summary>
        public static Material LitMaterial(string name, Color color, float roughness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                throw new System.InvalidOperationException("URP Lit shader not found.");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(MaterialsDir);
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 1f - roughness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
