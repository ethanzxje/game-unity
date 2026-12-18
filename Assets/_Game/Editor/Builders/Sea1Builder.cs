using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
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
    /// marker), a reef beside the route, and the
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
        /// <summary>World look pass 2026-12-15 (S6_Back showed the home jetty alone in the open sea): the father's stilt
        /// house of the Intro stands at the home jetty's root, facing the lighthouse; its stair foot (house frame
        /// <see cref="HouseStairFoot"/>, deck ~0.64 m) meets the jetty root (deck 0.56 m).</summary>
        public static readonly Vector3 HomeJettyRoot = HomeJettyTip - RouteDir * 6f;
        public static readonly Vector3 HouseStairFoot = new Vector3(1.65f, 0f, 5.4f);
        public const float HouseSetback = 2.5f;
        public const float HouseIslandRise = 1.20f;
        public const int QuayRisers = 7;
        public const float QuayTread = 0.34f;
        public const float QuayRise = 1.28f;
        public static Vector3 HousePosition => HomeJettyRoot - Quaternion.Euler(0f, StartYaw, 0f) * HouseStairFoot
            - RouteDir * HouseSetback + Vector3.up * HouseIslandRise;
        /// <summary>The bell in the jetty frame: Blender BELL_X -0.45 becomes Unity +0.45 (the FBX export flips X),
        /// BELL_Z 2.32, 0.15 m in from the tip.</summary>
        public static readonly Vector3 BellOnJetty = new Vector3(0.45f, 2.32f, 0.15f);
        /// <summary>Bow point in the boat frame: RowBoatEdit1 stem tip at +1.82 m (hull 3.42 m, BoatBuilder, 2026-12-12).</summary>
        public static readonly Vector3 BowLocal = new Vector3(0f, 0.3f, 1.82f);

        public static void Build(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            // Sea1ShorelineBuilder installs the scene-local coastal light after the land roots exist.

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
            var world = new GameObject("World");
            GameObject lighthouse = Place(world.transform, ArtImportBuilder.BeaconPrefab, Lighthouse, StartYaw + 180f);
            Transform jetty = BuildJetty(world.transform);
            var bellGo = new GameObject("Bell");
            bellGo.transform.SetParent(jetty, false);
            // In the bell the jetty model hangs on its post (sea1_props.py BELL_X / BELL_Z): the sound comes from what you see.
            bellGo.transform.localPosition = BellOnJetty;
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
            BuildHomeHouse(world.transform);
            for (int i = 0; i < SeaRocks.Length; i++)
            {
                Vector3 at = Start + RouteDir * SeaRocks[i].x + RouteLeft * SeaRocks[i].y;
                Place(world.transform, Quest3ArtBuilder.SeaRocksPrefab(Quest3ArtBuilder.SeaRocks[i]), at, SeaRocks[i].z).name =
                    Quest3ArtBuilder.SeaRocks[i];
            }

            InstallCoastDressing(world.transform);
            Sea1ShorelineBuilder.Apply(scene, world.transform, log);
            ReferenceCoastBuilder.Install(scene,world.transform,log);
            ReferenceCoastBuilder.ApplyWaterAndSky(scene,world.transform,log,true);
            Sea1WildlifeBuilder.Install(scene,world.transform,log);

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
            // World look pass views (04-art-direction.md "Chapter 1 views", 2026-12-15).
            Vector3 eyeUp = new Vector3(0f, RowingPoolLayout.EyeHeight, 0f);
            View(views, "S3_Midway", Start + RouteDir * 45f + eyeUp, Quaternion.Euler(0f, StartYaw, 0f));
            View(views, "S4_Rocks", Start + RouteDir * SeaRocks[1].x + RouteLeft * (SeaRocks[1].y - 12f) + eyeUp,
                Quaternion.LookRotation(RouteLeft));
            View(views, "S5_Sun", Start + eyeUp, Quaternion.Euler(0f, 270f, 0f));
            View(views, "S6_Back", Start + eyeUp, Quaternion.Euler(0f, StartYaw + 180f, 0f));
            InstallPovView(views);
            InstallHarbourViews(views);
            InstallPelagicViews(views);
            InstallSwellViews(views);
            InstallShowcaseViews(views);

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            }
            log.AppendLine($"scene {ScenePath}: boat at {Start} yaw {StartYaw}, lighthouse 1 at {Lighthouse} ({Vector3.Distance(Start, Lighthouse):F0} m), jetty tip {JettyTip}, bell, reef {Reef}, {SeaRocks.Length} rock outcrops, current off");
        }

        /// <summary>New visual modules are kept behind existing landmarks, out of the rowing and step paths.</summary>
        public static void InstallCoastDressing(Transform world)
        {
            Transform old = world.Find("CoastDressing");
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var detail = new GameObject("CoastDressing");
            detail.transform.SetParent(world, false);
            Quest3ArtBuilder.PlaceCoastModule("KeeperIslandApron", detail.transform, Lighthouse + RouteDir * 8.5f + RouteLeft * 2f, StartYaw + 92f);
            GameObject masonry = Quest3ArtBuilder.PlaceCoastModule("KeeperTerrace", detail.transform,
                Lighthouse + RouteDir * 5f + RouteLeft * 7f, StartYaw + 20f);
            Quest3ArtBuilder.PlaceCoastModule("KeeperHomeIsland", detail.transform,
                HomeJettyRoot, StartYaw + 180f, true);
            Quest3ArtBuilder.PlaceCoastModule("KeeperSeawardShelf", detail.transform,
                Lighthouse - RouteDir * 2.2f - RouteLeft * 1.3f, StartYaw - 15f, true);
            Transform house = world.Find("HomeHouse");
            if (house != null)
            {
                house.position = HousePosition;
                PrefabUtility.RecordPrefabInstancePropertyModifications(house);
                Quest3ArtBuilder.ApplySea1HouseFinish(house);
            }
            InstallHomeAccess(world);
            Quest3ArtBuilder.PlaceCoastModule("KeeperSplitStack", detail.transform, Start + RouteDir * 70f + RouteLeft * 37f, StartYaw + 146f);
            Quest3ArtBuilder.ApplySea1Slate(world, masonry.transform);
        }

        private static void InstallHomeAccess(Transform world)
        {
            Transform old = world.Find("HomeAccess");
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            var access = new GameObject("HomeAccess");
            access.transform.SetParent(world, false);
            access.transform.SetPositionAndRotation(HomeJettyRoot, Quaternion.Euler(0f, StartYaw + 180f, 0f));
            Quest3ArtBuilder.PlaceQuayArt("KeeperQuaySteps", access.transform, false);
            Quest3ArtBuilder.PlaceQuayArt("KeeperQuayRails", access.transform, true);
            for (int i = 0; i < QuayRisers; i++)
            {
                var step = new GameObject("Tread_" + (i + 1));
                step.transform.SetParent(access.transform, false);
                var box = step.AddComponent<BoxCollider>();
                float top = 0.56f + (i + 1) * (QuayRise / QuayRisers);
                box.center = new Vector3(0f, top - 0.08f, (i + 0.5f) * QuayTread);
                box.size = new Vector3(1.72f, 0.16f, QuayTread);
            }
            BoxCollider landing = access.AddComponent<BoxCollider>();
            landing.center = new Vector3(0f, 1.76f, 2.49f);
            landing.size = new Vector3(1.75f, 0.16f, 0.26f);
        }

        public static void InstallShowcaseViews(GameObject views)
        {
            // The S5 westward pose predates the dawn preset. Keep its old bearing for historical comparisons.
            SetPovView(views, "S32_Seated", Start - RouteDir * .316f + Vector3.up * RowingPoolLayout.EyeHeight,
                Quaternion.Euler(8f, 22.5f, 0f));
            SetPovView(views, "S33_Island", HomeJettyRoot - RouteDir * 2.49f + Vector3.up * (1.84f + 1.6f),
                Quaternion.Euler(22f, StartYaw + 14f, 0f));
        }

        public static void InstallSwellViews(GameObject views)
        {
            Vector3 p = Start + RouteDir * 9f + RouteLeft * 3f + Vector3.up * .34f;
            Vector3 q = HomeJettyRoot + RouteDir * 2.9f + RouteLeft * 3.5f + Vector3.up * .44f;
            SetPovView(views, "S14_SwellSkim", p, Quaternion.LookRotation(RouteDir + RouteLeft * .38f));
            SetPovView(views, "S15_QuayWaveGauge", q, Quaternion.LookRotation(HomeJettyRoot - RouteDir * 1.9f + Vector3.up*.18f - q));
            Vector3 sand = Sea1ShorelineBuilder.SandCentre;
            Vector3 shore = sand - RouteLeft * 3.75f + RouteDir * 3.2f + Vector3.up * .77f;
            Vector3 towardShelf = sand + RouteLeft * 5.6f + RouteDir * 1.35f + Vector3.up * .06f;
            SetPovView(views, "S16_SunlitPocket", shore, Quaternion.LookRotation(towardShelf - shore));
            Vector3 runupEye = sand - RouteLeft * 2.3f + RouteDir * 4.87f + Vector3.up * .60f;
            Vector3 runupFocus = sand + RouteLeft * 2.2f + RouteDir *.56f + Vector3.up * .14f;
            SetPovView(views, "S17_CrestAndRunup", runupEye, Quaternion.LookRotation(runupFocus - runupEye));
        }

        public static void InstallPelagicViews(GameObject views)
        {
            Vector3 p1 = Start - RouteDir * .35f + RouteLeft * .13f + Vector3.up * .92f;
            Vector3 p2 = HomeJettyRoot + RouteDir * 1.6f + RouteLeft * 2.5f + Vector3.up * .94f;
            Vector3 p3 = Start + RouteDir * 42f - RouteLeft * 1.8f + Vector3.up * .46f;
            SetPovView(views, "S11_StarboardDown", p1,
                Quaternion.LookRotation(Start - RouteDir * 2.8f - RouteLeft * 2.3f - p1));
            SetPovView(views, "S12_DockShelfDown", p2,
                Quaternion.LookRotation(HomeJettyRoot - RouteDir * 1.25f + RouteLeft * 3.10f - Vector3.up * .22f - p2));
            SetPovView(views, "S13_HorizonLow", p3, Quaternion.LookRotation(RouteLeft * 26f + RouteDir * 11f));
        }

        public static void InstallHarbourViews(GameObject views)
        {
            Vector3 oblique = HomeJettyRoot + RouteDir * 3.3f + RouteLeft * 7.0f + Vector3.up * 1.06f;
            Vector3 houseDeck = HomeJettyRoot - RouteDir * 3f + Vector3.up * 1.1f;
            SetPovView(views, "S9_HomeOblique", oblique, Quaternion.LookRotation(houseDeck - oblique));
            Vector3 low = HomeJettyTip + RouteDir * 1.51f - RouteLeft * 2.70f + Vector3.up * 0.17f;
            Vector3 beam = HomeJettyTip - RouteDir * 2.4f + Vector3.up * 0.39f;
            SetPovView(views, "S10_HomeUnderside", low, Quaternion.LookRotation(beam - low));
        }

        public static void InstallPovView(GameObject views)
        {
            Vector3 seatedEye = Start - RouteDir * 0.316f + Vector3.up * RowingPoolLayout.EyeHeight;
            SetPovView(views, "S7_PovDown", seatedEye, Quaternion.Euler(52f, StartYaw, 0f));
            SetPovView(views, "S8_PovLeaning", seatedEye + RouteLeft * 0.12f, Quaternion.Euler(47f, StartYaw + 9f, 0f));
        }

        private static void SetPovView(GameObject views, string name, Vector3 position, Quaternion rotation)
        {
            Transform existing = views.transform.Find("CaptureView_" + name);
            if (existing == null)
            {
                View(views, name, position, rotation);
            }
            else
            {
                existing.SetPositionAndRotation(position, rotation);
            }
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

        /// <summary>The father's house behind the start (backdrop only): its two realtime lights stay off here (Quest budget:
        /// no extra per-object lights in the rowing scene; the sunset sun lights it).</summary>
        private static Transform BuildHomeHouse(Transform parent)
        {
            GameObject house = Place(parent, Quest3ArtBuilder.WoodHousePrefab, HousePosition, StartYaw);
            house.name = "HomeHouse";
            foreach (Light l in house.GetComponentsInChildren<Light>(true))
            {
                l.enabled = false;
            }
            return house.transform;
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
