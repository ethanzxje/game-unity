using System.Text;
using MyVrGame.Boat;
using MyVrGame.Core.Flow;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds <c>StartScreen</c> (goal 2026-12-13 B6, decision log 2026-12-14): the evening sea seen from a fixed seat,
    /// the father's lighthouse 1 dark on the horizon, and nothing else; the menu panel (Start / Settings / Graphics /
    /// Quit) is the persistent <c>PauseMenuView</c> in its start mode, opened by GameFlow's StartScreen state. The rig
    /// follows the seat (never moved by the scene). Idempotent.
    /// </summary>
    public static class StartScreenBuilder
    {
        public static string ScenePath => SceneBuilder.ScenesDir + "/" + ChapterScenes.Start + ".uni" + "ty";

        /// <summary>Seated eye height above the water at the seat, m (a low jetty).</summary>
        public const float EyeAboveWater = 1.6f;

        public static void Build(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            TimeOfDayBuilder.Install(sun, TimeOfDayBuilder.Sunset, log);
            WaterSurfaceBuilder.Build(scene, log);
            WaterSource water = Sea1Builder.InScene<WaterSource>(scene);
            if (water != null)
            {
                var waterSo = new SerializedObject(water);
                waterSo.FindProperty("lane").FindPropertyRelative("enabled").boolValue = false;
                waterSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // The dark lighthouse the game is about, ahead on the horizon (yaw 0 = where the player faces).
            var beacon = ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.PrefabsDir + "/Beacon_Lighthouse.prefab");
            if (beacon != null)
            {
                var lh = (GameObject)PrefabUtility.InstantiatePrefab(beacon);
                lh.name = "Lighthouse";
                lh.transform.SetPositionAndRotation(new Vector3(-25f, 0f, 160f), Quaternion.Euler(0f, 200f, 0f));
            }

            var seatGo = new GameObject("Seat");
            BoatSeat seat = seatGo.AddComponent<BoatSeat>();
            BuilderUtil.SetRef(seat, "anchor", ChapterAssetsBuilder.Load<BoatSeatAnchor>(RigBuilder.SeatAnchorPath));
            BuilderUtil.SetRef(seat, "boat", seatGo.transform);
            var seatSo = new SerializedObject(seat);
            seatSo.FindProperty("waterLevel").floatValue = 0f;
            seatSo.FindProperty("eyeHeightAboveWater").floatValue = EyeAboveWater;
            seatSo.ApplyModifiedPropertiesWithoutUndo();

            var view = new GameObject("CaptureView_StartScreen");
            view.transform.SetPositionAndRotation(new Vector3(0f, EyeAboveWater, 0f), Quaternion.identity);

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: start screen (sea at sunset, lighthouse ahead, seat at eye {EyeAboveWater} m)");
        }
    }
}
