using System.Collections.Generic;
using System.Text;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using MyVrGame.Core.Pause;
using MyVrGame.Core.Telemetry;
using MyVrGame.Controls;
using MyVrGame.Radio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds the persistent scene (XR rig, screen fader, game flow, telemetry) and the build list. Idempotent: the
    /// scene is recreated from scratch every run, assets are loaded or created. Run through the unity CLI:
    /// <c>unity command script eval --code 'return MyVrGame.EditorTools.Builders.SceneBuilder.BuildAll();'</c>.
    /// Game builders for content scenes go next to this file and are called from <see cref="BuildAll"/>.
    /// </summary>
    public static class SceneBuilder
    {
        public const string CodeRoot = "Assets/_Game";
        public const string EventsDir = "Assets/_Game/Data/Events";
        public const string ScenesDir = CodeRoot + "/Scenes";
        public const string PersistentScene = "Persistent";
        /// <summary>The project's XR rig prefab (Meta OVRCameraRig / XR Origin based), made by project-setup.</summary>
        public const string RigPrefabPath = CodeRoot + "/Prefabs/XRRig.prefab";
        public const string FadeMaterialPath = CodeRoot + "/Art/Materials/M_ScreenFade.mat";
        public const string FadeShader = "MyVrGame/ScreenFade";

        /// <summary>Build everything this builder owns and return a summary for the CLI caller.</summary>
        public static string BuildAll()
        {
            BuilderUtil.RefuseDirtyScenes();
            var log = new StringBuilder();
            RenderQualityBuilder.Build(log);
            RigBuilder.Build(log);
            ArtImportBuilder.Build(log);
            MenuBuilder.Build(log);
            RowingPoolBuilder.Build(log);
            // Chapter 1 (decision log 2026-12-12: vertical slice before Gate 1).
            ChapterAssetsBuilder.Build(log);
            AudioMixBuilder.Build(log);
            IntroBuilder.Build(log);
            StartScreenBuilder.Build(log);
            Video360Builder.Build(log);
            Sea1Builder.Build(log);
            LampRoomBuilder.Build(log);
            BuildPersistent(log);
            // Every source of the built scenes and the boat prefab into its mixer group (05-audio.md Mix).
            AudioMixBuilder.RouteAll(log);
            // Last: bakes the finished interiors (Intro, LampRoom); any later scene change would need a new bake.
            LightBakeBuilder.BuildAll(log);
            UpdateBuildList(log);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        private static void BuildPersistent(StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera eye = BuildRig(scene, log);
            // Loaded after NewScene / BuildRig: a Single NewScene unloads unreferenced assets, which leaves
            // references loaded before it destroyed (seen as "value is missing" in SetRef).
            var loadRequested = BuilderUtil.LoadOrCreate<StringEventChannel>(EventsDir + "/LoadSceneRequested.asset");
            var sceneLoaded = BuilderUtil.LoadOrCreate<StringEventChannel>(EventsDir + "/SceneLoaded.asset");
            var telemetry = BuilderUtil.LoadOrCreate<TelemetryEventChannel>(EventsDir + "/Telemetry.asset");
            ScreenFader fader = eye.GetComponentInChildren<ScreenFader>(true);
            if (fader == null)
            {
                throw new System.InvalidOperationException($"{RigPrefabPath} has no ScreenFader under the eye camera.");
            }

            var pauseGo = new GameObject("PauseController");
            PauseController pause = pauseGo.AddComponent<PauseController>();
            BuilderUtil.SetRef(pause, "inputFocusChanged", AssetDatabase.LoadAssetAtPath<BoolEventChannel>(RigBuilder.Channel("InputFocusChanged")));
            BuilderUtil.SetRef(pause, "menuPressed", AssetDatabase.LoadAssetAtPath<VoidEventChannel>(RigBuilder.Channel("MenuPressed")));
            BuilderUtil.SetRef(pause, "pauseChanged", AssetDatabase.LoadAssetAtPath<BoolEventChannel>(RigBuilder.Channel("PauseChanged")));
            BuilderUtil.SetRef(pause, "menuOpenChanged", BuilderUtil.LoadOrCreate<BoolEventChannel>(RigBuilder.Channel("MenuOpenChanged")));

            var flowGo = new GameObject("GameFlow");
            GameFlow flow = flowGo.AddComponent<GameFlow>();
            BuilderUtil.SetRef(flow, "fader", fader);
            BuilderUtil.SetRef(flow, "loadSceneRequested", loadRequested);
            BuilderUtil.SetRef(flow, "sceneLoaded", sceneLoaded);
            // Without the chapter the rowing pool is the first content scene (10-roadmap.md Phase 1 order); with it the
            // game starts at the intro and plays Chapter 1 (02-gameplay.md demo flow).
            BuilderUtil.SetString(flow, "firstScene", RowingPoolLayout.SceneName);
            var flowSo = new SerializedObject(flow);
            flowSo.FindProperty("runChapter").boolValue = true;
            flowSo.ApplyModifiedPropertiesWithoutUndo();
            BuilderUtil.SetRef(flow, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
            BuilderUtil.SetRef(flow, "chapterStateApplied", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateApplied));
            string[] signals =
            {
                ChapterAssetsBuilder.IntroFinished, ChapterAssetsBuilder.TutorialFinished, ChapterAssetsBuilder.BoatDocked,
                ChapterAssetsBuilder.LightIsLit, ChapterAssetsBuilder.LightSequenceFinished, ChapterAssetsBuilder.KeepsakeSeen,
                ChapterAssetsBuilder.KeepsakeOpened, ChapterAssetsBuilder.MemoryFinished, ChapterAssetsBuilder.EndingFinished,
                ChapterAssetsBuilder.CreditsFinished, ChapterAssetsBuilder.StartRequested, ChapterAssetsBuilder.NewJourneyRequested,
            };
            foreach (string signal in signals)
            {
                BuilderUtil.SetRef(flow, char.ToLowerInvariant(signal[0]) + signal.Substring(1), ChapterAssetsBuilder.Void(signal));
            }
            BuilderUtil.SetRef(flow, "cutFadeRequested", IntroBuilder.CutFadeChannel());
            HideHandsInCutScenes(eye.transform.root, log);

            // The father's radio lives here so its hint state survives scene changes (02-gameplay.md §9–10).
            var radioGo = new GameObject("FatherRadio");
            FatherRadio radio = radioGo.AddComponent<FatherRadio>();
            BuilderUtil.SetRef(radio, "gatewayAnchor", AssetDatabase.LoadAssetAtPath<InputGatewayAnchor>(RigBuilder.InputAnchorPath));
            BuilderUtil.SetRef(radio, "speakerAnchor", ChapterAssetsBuilder.Load<RadioSpeakerAnchor>(ChapterAssetsBuilder.SpeakerAnchorPath));
            BuilderUtil.SetRef(radio, "lines", ChapterAssetsBuilder.Load<RadioLineTable>(ChapterAssetsBuilder.LinesAsset));
            BuilderUtil.SetRef(radio, "hapticRequested", AssetDatabase.LoadAssetAtPath<HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested")));
            BuilderUtil.SetRef(radio, "radioLineRequested", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.RadioLineRequested));
            BuilderUtil.SetRef(radio, "hintContextChanged", ChapterAssetsBuilder.Str(ChapterAssetsBuilder.HintContextChanged));
            BuilderUtil.SetRef(radio, "chapterStateChanged", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateChanged));
            BuilderUtil.SetRef(radio, "radioFadeRequested", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.RadioFadeRequested));
            BuilderUtil.SetRef(radio, "hintProgress", ChapterAssetsBuilder.Void(ChapterAssetsBuilder.HintProgress));
            BuilderUtil.SetRef(radio, "stepOffered", ChapterAssetsBuilder.Bool(ChapterAssetsBuilder.StepOffered));
            BuilderUtil.SetRef(radio, "radioSpeaking", ChapterAssetsBuilder.Bool(ChapterAssetsBuilder.RadioSpeaking));
            BuilderUtil.SetRef(radio, "subtitleRequested", MenuBuilder.SubtitleChannel());
            // Music and ambience duck under the father's voice (05-audio.md Mix; snapshots of AudioMixBuilder.MixerPath).
            AudioMixBuilder.AddDucker(radioGo, log);
            BuildRadioVoice(radio, log);

            BuildShore(eye, fader);
            // Pause menu, settings and guide cards (06-ui-ux.md).
            MenuBuilder.AddToPersistent(scene, eye, pause, flow, RowingPoolLayout.SceneName, log);

            var telemetryGo = new GameObject("TelemetryRecorder");
            TelemetryRecorder recorder = telemetryGo.AddComponent<TelemetryRecorder>();
            BuilderUtil.SetRef(recorder, "channel", telemetry);

            // Fixed view for XR captures (kit tools/playmode/capture-xr.sh): seated eye height 0.9 m, looking along +Z.
            // Content scenes add their own CaptureView_<Name> transforms (skill level-design).
            var views = new GameObject("CaptureViews");
            var start = new GameObject("CaptureView_Start");
            start.transform.SetParent(views.transform, false);
            start.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            BuilderUtil.EnsureFolder(ScenesDir);
            string path = ScenesDir + "/" + PersistentScene + ".unity";
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new System.InvalidOperationException($"Could not save {path}.");
            }
            log.AppendLine($"scene {path}: XRRig, PauseController, GameFlow (Chapter 1), FatherRadio, PlayerBody, ShoreController, TelemetryRecorder, SettingsService, GuideCardDirector, PauseMenu, CaptureView_Start");
        }

        /// <summary>Path of the Wit app asset (Meta → Voice SDK → Get Started; client token only).</summary>
        public const string WitConfigurationPath = "Assets/WitConfiguration.asset";

        /// <summary>
        /// The radio's microphone (docs/game/radio/README.md): Voice SDK AppVoiceExperience + WitRadioVoice, push-to-talk
        /// timings, registered for FatherRadio through the VoiceInputAnchor. Without the Wit asset the radio keeps its
        /// offline stub (A = "hint").
        /// </summary>
        private static void BuildRadioVoice(FatherRadio radio, StringBuilder log)
        {
            var anchor = BuilderUtil.LoadOrCreate<VoiceInputAnchor>(ChapterAssetsBuilder.VoiceAnchorPath);
            BuilderUtil.SetRef(radio, "voiceAnchor", anchor);
            var go = new GameObject("RadioVoice");
            MyVrGame.Voice.WitRadioVoice mic = go.AddComponent<MyVrGame.Voice.WitRadioVoice>();
            BuilderUtil.SetRef(mic, "anchor", anchor);
            var wit = AssetDatabase.LoadAssetAtPath<ScriptableObject>(WitConfigurationPath);
            // The Wit asset is git-ignored (it holds the client token): a machine without it builds the offline radio.
            if (wit != null)
            {
                BuilderUtil.SetRef(mic, "witConfiguration", wit);
            }
            mic.ApplyPushToTalkSettings();
            log.AppendLine(wit != null
                ? $"radio voice: Wit app {WitConfigurationPath}, push-to-talk on A"
                : $"radio voice: WARNING no {WitConfigurationPath}; the radio uses its offline stub");
        }

        /// <summary>
        /// On foot (02-gameplay.md 4b): the walking body (CharacterController, inactive while seated) and the shore
        /// controller that steps between the boat and the landing spots. Numbers: 02-gameplay.md 4b table.
        /// </summary>
        private static void BuildShore(Camera eye, ScreenFader fader)
        {
            var inputAnchor = BuilderUtil.LoadOrCreate<MyVrGame.Controls.InputGatewayAnchor>(RigBuilder.InputAnchorPath);
            var seatAnchor = BuilderUtil.LoadOrCreate<MyVrGame.Boat.BoatSeatAnchor>(RigBuilder.SeatAnchorPath);
            var spots = BuilderUtil.LoadOrCreate<MyVrGame.Shore.LandingSpotSet>(RowingPoolBuilder.LandingSpotSetPath);
            var motion = BuilderUtil.LoadOrCreate<FloatEventChannel>(RigBuilder.Channel("OnFootMotion"));
            var onFoot = BuilderUtil.LoadOrCreate<BoolEventChannel>(RigBuilder.Channel("OnFootChanged"));
            var haptics = BuilderUtil.LoadOrCreate<MyVrGame.Controls.HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested"));

            var bodyGo = new GameObject("PlayerBody");
            CharacterController cc = bodyGo.AddComponent<CharacterController>();
            cc.radius = 0.25f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.02f;
            cc.minMoveDistance = 0f;
            cc.enabled = false;
            var body = bodyGo.AddComponent<MyVrGame.Shore.WalkBody>();
            BuilderUtil.SetRef(body, "inputAnchor", inputAnchor);
            BuilderUtil.SetRef(body, "head", eye.transform);
            BuilderUtil.SetRef(body, "motionChanged", motion);
            // "Walk direction" setting (07-comfort.md): Look (default) or LookAtStart.
            var walkSettings = bodyGo.AddComponent<MyVrGame.Shore.WalkSettingsApplier>();
            BuilderUtil.SetRef(walkSettings, "settings", BuilderUtil.LoadOrCreate<MyVrGame.Core.Settings.GameSettingsAnchor>(RigBuilder.SettingsAnchorPath));
            BuilderUtil.SetRef(walkSettings, "walkBody", body);

            var shoreGo = new GameObject("ShoreController");
            var shore = shoreGo.AddComponent<MyVrGame.Shore.ShoreController>();
            BuilderUtil.SetRef(shore, "inputAnchor", inputAnchor);
            BuilderUtil.SetRef(shore, "stepOffered", ChapterAssetsBuilder.Bool(ChapterAssetsBuilder.StepOffered));
            BuilderUtil.SetRef(shore, "seatAnchor", seatAnchor);
            BuilderUtil.SetRef(shore, "landingSpots", spots);
            BuilderUtil.SetRef(shore, "walkBody", body);
            BuilderUtil.SetRef(shore, "rigFollower", eye.GetComponentInParent<MyVrGame.Boat.RigFollower>(true));
            BuilderUtil.SetRef(shore, "fader", fader);
            BuilderUtil.SetRef(shore, "hapticRequested", haptics);
            BuilderUtil.SetRef(shore, "onFootChanged", onFoot);
            // Walking freezes while the memory overlay hides the lamp room (its floor), see ShoreRules.FreezesWalking.
            BuilderUtil.SetRef(shore, "chapterStateApplied", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateApplied));
        }

        private static Camera BuildRig(Scene scene, StringBuilder log)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
            if (prefab != null)
            {
                var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Camera cam = null;
                foreach (Camera c in rig.GetComponentsInChildren<Camera>(true))
                {
                    if (c.name == "CenterEyeAnchor")
                    {
                        cam = c;
                    }
                }
                if (cam == null)
                {
                    throw new System.InvalidOperationException($"{RigPrefabPath} has no Camera.");
                }
                log.AppendLine($"rig: {RigPrefabPath}");
                return cam;
            }
            // Placeholder until project-setup makes the real rig prefab: renders in XR but has no head tracking.
            var root = new GameObject("XRRig");
            var offset = new GameObject("CameraOffset");
            offset.transform.SetParent(root.transform, false);
            var eyeGo = new GameObject("CenterEyeAnchor");
            eyeGo.transform.SetParent(offset.transform, false);
            eyeGo.tag = "MainCamera";
            Camera eye = eyeGo.AddComponent<Camera>();
            eye.nearClipPlane = 0.05f;
            eyeGo.AddComponent<AudioListener>();
            log.AppendLine($"WARNING placeholder rig without head tracking: create {RigPrefabPath} (skill project-setup)");
            return eye;
        }

        /// <summary>The fade material (created when missing), shared by the rig builder.</summary>
        public static Material FadeMaterial()
        {
            Shader shader = Shader.Find(FadeShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException($"Shader '{FadeShader}' not found (is it imported and compiling?).");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FadeMaterialPath);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(FadeMaterialPath.Substring(0, FadeMaterialPath.LastIndexOf('/')));
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, FadeMaterialPath);
            }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// The player's hands are not drawn while the player only watches: the intro cut scene and the 360° memory
        /// (16-scene-script.md scenes 1 and 8). One <see cref="ChapterStateVisibility"/> per hand visual of the rig.
        /// </summary>
        private static void HideHandsInCutScenes(Transform rig, StringBuilder log)
        {
            var go = new GameObject("HandsVisibility");
            int count = 0;
            foreach (string name in new[] { "LeftHandVisual", "RightHandVisual" })
            {
                Transform hand = LampRoomBuilder.FindDeep(rig, name);
                if (hand == null)
                {
                    log.AppendLine($"WARNING: rig has no {name}; it stays visible in the intro and the memory");
                    continue;
                }
                ChapterStateVisibility vis = go.AddComponent<ChapterStateVisibility>();
                BuilderUtil.SetRef(vis, "chapterStateApplied", ChapterAssetsBuilder.Int(ChapterAssetsBuilder.ChapterStateApplied));
                BuilderUtil.SetRef(vis, "target", hand.gameObject);
                var so = new SerializedObject(vis);
                SerializedProperty hidden = so.FindProperty("hiddenIn");
                hidden.arraySize = 2;
                hidden.GetArrayElementAtIndex(0).enumValueIndex = (int)ChapterState.Intro;
                hidden.GetArrayElementAtIndex(1).enumValueIndex = (int)ChapterState.Memory;
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
            }
            log.AppendLine($"hands hidden in Intro and Memory: {count} hand visual(s)");
        }

        /// <summary>Persistent scene first, then every other scene under <see cref="ScenesDir"/> in name order.</summary>
        private static void UpdateBuildList(StringBuilder log)
        {
            var list = new List<EditorBuildSettingsScene>();
            string persistent = ScenesDir + "/" + PersistentScene + ".unity";
            list.Add(new EditorBuildSettingsScene(persistent, true));
            var others = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { ScenesDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p != persistent)
                {
                    others.Add(p);
                }
            }
            others.Sort(System.StringComparer.Ordinal);
            foreach (string p in others)
            {
                list.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
            log.AppendLine($"build list: {list.Count} scene(s), {PersistentScene} first");
        }
    }
}
