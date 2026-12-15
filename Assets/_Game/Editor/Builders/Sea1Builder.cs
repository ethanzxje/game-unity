using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using MyVrGame.Radio;
using MyVrGame.Rowing;
using MyVrGame.Story;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds <c>Sea1</c> (scenes 2–3, 03-content.md §2): the lagoon water and the boat of the rowing pool, the route on the
    /// lagoon diagonal (decision 2026-12-12: start (−32, −32) facing lighthouse 1, 116 m away (110 m until the island moved 6 m back for the jetty); current lane off; the far
    /// lighthouses 2–7 are past the fog and left out), lighthouse 1 with its jetty and bell (the only guide, no
    /// marker), a reef beside the route, the father's radio speaker on the boat and the
    /// <see cref="SeaJourneyDirector"/>. Idempotent.
    /// </summary>
    public static class Sea1Builder
    {
        public static readonly string ScenePath = SceneBuilder.ScenesDir + "/" + ChapterScenes.Sea + ".uni" + "ty";
        public static readonly Vector3 Start = new Vector3(-32f, RowingPoolLayout.WaterLevel, -32f);
        public const float StartYaw = 45f;
        // 6 m further along the route than the first layout (46, 46): the island's rim is ~12.5 m from its centre on the
        // jetty side, so at 14 m the 10 m jetty lay almost wholly on the rock; now ~7.5 m of it stands in the water.
        public static readonly Vector3 Lighthouse = new Vector3(50.25f, RowingPoolLayout.WaterLevel, 50.25f);
        /// <summary>Jetty tip, on the route 20 m short of the lighthouse.</summary>
        public static readonly Vector3 JettyTip = new Vector3(36f, RowingPoolLayout.WaterLevel, 36f);
        /// <summary>Route direction (start → lighthouse 1) and its left, horizontal.</summary>
        public static readonly Vector3 RouteDir = new Vector3(0.70710678f, 0f, 0.70710678f);
        public static readonly Vector3 RouteLeft = new Vector3(-0.70710678f, 0f, 0.70710678f);
        /// <summary>Reef cluster 55 m along the route, 6 m to its left (03-content.md §2 beat 7).</summary>
        public static readonly Vector3 Reef = Start + RouteDir * 55f + RouteLeft * 6f;
        /// <summary>
        /// Sea rock outcrops (user request 2026-12-12: three, a different number of rocks each — A 3, B 5, C 8): along
        /// the route (m from the start), signed distance to its left (m), yaw (degrees). 30–38 m off the route, so they
        /// frame the crossing without standing in it; the reef (6 m left at 55 m) stays the only obstacle near it.
        /// </summary>
        public static readonly Vector3[] SeaRocks =
        {
            new Vector3(25f, -30f, 20f), new Vector3(70f, 32f, 135f), new Vector3(100f, -38f, 250f),
        };

        /// <summary>Home jetty: the boat starts beside it (03-content.md §2); its tip is 3 m behind the boat's centre.</summary>
        public static readonly Vector3 HomeJettyTip = Start - RouteDir * 3f;
        /// <summary>Bow point in the boat frame: RowBoatEdit1 stem tip at +1.82 m (hull 3.42 m, BoatBuilder, 2026-12-12).</summary>
        public static readonly Vector3 BowLocal = new Vector3(0f, 0.3f, 1.82f);

        public static void Build(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            // RowingGame's region 1 "calm dusk" (03-content.md §2: the crossing happens at sunset; user request 2026-12-12).
            TimeOfDayBuilder.Install(sun, TimeOfDayBuilder.Sunset, log);

            WaterSurfaceBuilder.Build(scene, log);
            DisableCurrent(scene);
            BoatBuilder.Build(scene, log);
            OarFeedbackBuilder.Build(scene, log);

            BoatBody boat = InScene<BoatBody>(scene);
            OarRig oars = InScene<OarRig>(scene);
            Transform rig = boat.transform.root;
            rig.SetPositionAndRotation(Start, Quaternion.Euler(0f, StartYaw, 0f));
            var bow = new GameObject("Bow");
            bow.transform.SetParent(boat.transform, false);
            bow.transform.localPosition = BowLocal;
            Transform radio = LampRoomBuilder.FindDeep(rig, "Radio");
            if (radio == null)
            {
                throw new System.InvalidOperationException("BoatRig has no Radio (Quest3ArtBuilder Rowboat_Visual).");
            }
            LampRoomBuilder.AddSpeaker(radio);

            var world = new GameObject("World");
            GameObject lighthouse = Place(world.transform, ArtImportBuilder.BeaconPrefab, Lighthouse, StartYaw + 180f);
            Transform jetty = BuildJetty(world.transform);
            var bellGo = new GameObject("Bell");
            bellGo.transform.SetParent(jetty, false);
            bellGo.transform.localPosition = new Vector3(0f, 2f, 0f);
            AudioSource bell = bellGo.AddComponent<AudioSource>();
            bell.clip = ChapterAssetsBuilder.Clip("SFX_Bell");
            bell.loop = true;
            bell.playOnAwake = true;
            bell.spatialBlend = 1f;
            // Linear roll-off so the bell is heard from the start (~96 m) and grows as the boat closes in.
            bell.rolloffMode = AudioRolloffMode.Linear;
            bell.minDistance = 5f;
            bell.maxDistance = 170f;
            bell.dopplerLevel = 0f;
            // Under the waves, not over them: the clip rings every 10 s (user 2026-12-12, fewer and more spaced sounds).
            bell.volume = 0.55f;
            Transform reef = BuildReef(world.transform);
            BuildHomeJetty(world.transform);
            for (int i = 0; i < SeaRocks.Length; i++)
            {
                Vector3 at = Start + RouteDir * SeaRocks[i].x + RouteLeft * SeaRocks[i].y;
                Place(world.transform, Quest3ArtBuilder.SeaRocksPrefab(Quest3ArtBuilder.SeaRocks[i]), at, SeaRocks[i].z).name =
                    Quest3ArtBuilder.SeaRocks[i];
            }

            var logic = new GameObject("Logic");
            SeaJourneyDirector director = logic.AddComponent<SeaJourneyDirector>();
            BuilderUtil.SetRef(director, "boat", boat);
            BuilderUtil.SetRef(director, "oars", oars);
            BuilderUtil.SetRef(director, "strokeCompleted", ChapterAssetsBuilder.Load<StrokeCompletedEventChannel>(SceneBuilder.EventsDir + "/StrokeCompleted.asset"));
            BuilderUtil.SetRef(director, "tutorialFinished", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.TutorialFinished));
            BuilderUtil.SetRef(director, "boatDocked", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.BoatDocked));
            BuilderUtil.SetRef(director, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(director, "hintContextChanged", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.HintContextChanged));
            BuilderUtil.SetRef(director, "hintProgress", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.HintProgress));
            BuilderUtil.SetRef(director, "guideRequested", ChapterAssetsBuilder.Load<StringEventChannel>(RigBuilder.Channel("GuideRequested")));
            BuilderUtil.SetRef(director, "hapticRequested", ChapterAssetsBuilder.Load<HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested")));
            BuilderUtil.SetRef(director, "lighthouse", lighthouse.transform);
            BuilderUtil.SetRef(director, "jetty", jetty);
            BuilderUtil.SetRef(director, "reef", reef);
            BuilderUtil.SetRef(director, "bow", bow.transform);
            AudioSource thud = ChapterAssetsBuilder.Source(jetty, "DockThud", ChapterAssetsBuilder.Clip("SFX_DockThud"), true);
            BuilderUtil.SetRef(director, "dockSound", thud);
            // Beds of scenes 2–4 (05-audio.md): sea and wind all the time, the rowing music from the end of the tutorial.
            ChapterAssetsBuilder.Source(logic.transform, "Waves", ChapterAssetsBuilder.Clip("SFX_WavesLoop"), false, true, true, volume: 0.35f);
            ChapterAssetsBuilder.Source(logic.transform, "Wind", ChapterAssetsBuilder.Clip("SFX_WindLoop"), false, true, true, volume: 0.12f);
            AudioSource rowingMusic = ChapterAssetsBuilder.Source(logic.transform, "RowingMusic", ChapterAssetsBuilder.Clip("Music_Rowing"), false, true, volume: 0.18f);
            BuilderUtil.SetRef(director, "rowingMusic", rowingMusic);

            var views = new GameObject("CaptureViews");
            View(views, "S1_Start", Start + new Vector3(0f, RowingPoolLayout.EyeHeight, 0f), Quaternion.Euler(0f, StartYaw, 0f));
            View(views, "S2_Jetty", JettyTip + new Vector3(-6f, RowingPoolLayout.EyeHeight, -6f), Quaternion.Euler(0f, StartYaw, 0f));

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: boat at {Start} yaw {StartYaw}, lighthouse 1 at {Lighthouse} ({Vector3.Distance(Start, Lighthouse):F0} m), jetty tip {JettyTip}, bell, reef {Reef}, {SeaRocks.Length} rock outcrops, current off");
        }

        private static void DisableCurrent(Scene scene)
        {
            WaterSource source = InScene<WaterSource>(scene);
            var so = new SerializedObject(source);
            so.FindProperty("lane").FindPropertyRelative("enabled").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>First component of type T under the scene's roots (no Find* in project code, lint CS010).</summary>
        public static T InScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }
            throw new System.InvalidOperationException($"{scene.name}: no {typeof(T).Name}.");
        }

        private static GameObject Place(Transform parent, string prefabPath, Vector3 position, float yaw)
        {
            var prefab = ChapterAssetsBuilder.Load<GameObject>(prefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        /// <summary>Jetty model (2 × 10 m deck on piles) from the island toward the route; the tip is the dock point.</summary>
        private static Transform BuildJetty(Transform parent)
        {
            GameObject root = Place(parent, Quest3ArtBuilder.JettyPrefab, JettyTip, StartYaw);
            root.name = "Jetty";
            return root.transform;
        }

        /// <summary>Home jetty model (2 × 6 m): the boat starts beside its tip, the deck runs back from the route.</summary>
        private static Transform BuildHomeJetty(Transform parent)
        {
            GameObject root = Place(parent, Quest3ArtBuilder.HomeJettyPrefab, HomeJettyTip, StartYaw + 180f);
            root.name = "HomeJetty";
            return root.transform;
        }

        /// <summary>Reef model: low rocks breaking the surface, 8–12 m beside the route.</summary>
        private static Transform BuildReef(Transform parent)
        {
            GameObject root = Place(parent, Quest3ArtBuilder.ReefPrefab, Reef, 0f);
            root.name = "Reef";
            return root.transform;
        }

        private static void View(GameObject parent, string name, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("CaptureView_" + name);
            go.transform.SetParent(parent.transform, false);
            go.transform.SetPositionAndRotation(position, rotation);
        }
    }
}
