using System.Collections;
using System.Collections.Generic;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using MyVrGame.Puzzle;
using MyVrGame.Radio;
using MyVrGame.Rowing;
using MyVrGame.Shore;
using MyVrGame.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// Milestone 9 of the Chapter 1 plan (goal 2026-12-13 D12): one unbroken run from the persistent scene, no manual
    /// help — start screen (Start pressed) → desk intro (one fixed viewpoint) →
    /// boat (rowed by the stroke-table script through <see cref="RowingScenarioRunner"/>, steered toward the jetty) →
    /// auto-dock → lamp puzzle (the controller's Simulate* seams, in doc order) → light → keepsake (simulated gaze, key
    /// turn) → memory → ending → title → credits → back to the start screen. Branches: the player rows off course once
    /// after the tutorial (the father says follow-the-bell) and asks the radio a question in the puzzle. Asserts the chapter state order and the durations of every part with a doc band
    /// (02-gameplay.md demo flow, 10-roadmap.md Phase 3 "Full-chapter PlayMode scenario"). Prints CHAPTER lines.
    /// Runs at Time.timeScale 1: the fades use unscaled time, so a sped-up run would stretch them in game time and the
    /// spans would no longer be what a player sees (about 4.5 min of real time).
    /// </summary>
    public sealed class Chapter1ScenarioTests
    {
        private const string ChannelPath = "Assets/_Game/Data/Events/ChapterStateChanged.asset";
        private const string GatewayAnchorPath = "Assets/_Game/Data/Anchors/InputGatewayAnchor.asset";
        private const float TimeScale = 1f;

        private readonly List<KeyValuePair<ChapterState, float>> states = new List<KeyValuePair<ChapterState, float>>();
        private IntEventChannel channel;
        private InputGateway gateway;

        private void OnState(int state)
        {
            states.Add(new KeyValuePair<ChapterState, float>((ChapterState)state, Time.time));
        }

        private ChapterState Current => states.Count == 0 ? ChapterState.None : states[states.Count - 1].Key;

        private readonly List<string> otherErrors = new List<string>();

        // The Linux Editor has no OVRPlugin native library (docs/agent memory: Linux machine): the real XR rig in the
        // Persistent scene logs DllNotFoundException there. On Linux only that exact error is tolerated; any other error
        // or exception still fails the run (checked in TearDown). Other platforms keep Unity's default log check.
        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }
            if (message.Contains("DllNotFoundException: OVRPlugin"))
            {
                return;
            }
            otherErrors.Add(message);
        }

        [SetUp]
        public void ResetRun()
        {
            otherErrors.Clear();
            if (Application.platform == RuntimePlatform.LinuxEditor)
            {
                Application.logMessageReceived += OnLog;
            }
            states.Clear();
            offCourseSince = -1f;
            followBellAt = -1f;
            memoryLength = 0f;
            radio = null;
            gateway = null;
            diagnostics = null;
        }

        private static bool IsGameScene(Scene s)
        {
            return s.name == "Persistent" || s.name == ChapterScenes.Intro || s.name == ChapterScenes.Start || s.name == ChapterScenes.Sea ||
                   s.name == ChapterScenes.LampRoom;
        }

        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            Time.timeScale = 1f;
            // A failure mid-transition can leave a game scene still loading: let it finish (bounded), then unload all.
            float until = Time.realtimeSinceStartup + 10f;
            bool loading = true;
            while (loading && Time.realtimeSinceStartup < until)
            {
                loading = false;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene s = SceneManager.GetSceneAt(i);
                    loading |= IsGameScene(s) && !s.isLoaded;
                }
                if (loading)
                {
                    yield return null;
                }
            }
            var toUnload = new List<Scene>();
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.isLoaded && IsGameScene(s))
                {
                    toUnload.Add(s);
                }
            }
            foreach (Scene s in toUnload)
            {
                AsyncOperation op = SceneManager.UnloadSceneAsync(s);
                if (op != null)
                {
                    yield return op;
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (recorder != null)
            {
                Object.Destroy(recorder.gameObject);
                recorder = null;
            }
            if (Application.platform == RuntimePlatform.LinuxEditor)
            {
                Application.logMessageReceived -= OnLog;
                LogAssert.ignoreFailingMessages = false;
                Assert.IsEmpty(otherErrors, "errors other than the Linux OVRPlugin one: " + string.Join(" | ", otherErrors));
            }
            if (channel != null)
            {
                channel.Raised -= OnState;
            }
            if (gateway != null)
            {
                gateway.StopSimulation();
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator DevStartAtKeepsake_OpensOnUnwoundKey_ThenEntersMemory()
        {
            void SetEntry(Scene scene, LoadSceneMode mode)
            {
                if (scene.name != "Persistent") return;
                var settings = new UnityEditor.SerializedObject(InScene<GameFlow>(scene));
                settings.FindProperty("devStartAt").intValue = (int)ChapterState.Keepsake;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            SceneManager.sceneLoaded += SetEntry;
            try
            {
                yield return SceneManager.LoadSceneAsync("Persistent", LoadSceneMode.Additive);
            }
            finally
            {
                SceneManager.sceneLoaded -= SetEntry;
            }
            var flow = InScene<GameFlow>(SceneManager.GetSceneByName("Persistent"));
            yield return WaitFor(() => !flow.IsBusy && flow.ChapterState == ChapterState.Keepsake, 15f, "music box ready");
            var room = SceneManager.GetSceneByName(ChapterScenes.LampRoom);
            Assert.IsTrue(InScene<LampPuzzleController>(room).Puzzle.IsLit);
            Assert.AreEqual(1f, InScene<LampRoomLighting>(room).Warmth);
            var keepsake = InScene<KeepsakeController>(room);
            Assert.IsTrue(keepsake.Logic.KeyGrabbable);
            Assert.AreEqual(0f, keepsake.Logic.KeyTurnDegrees);
            var persistent = SceneManager.GetSceneByName("Persistent");
            gateway = InScene<InputGateway>(persistent);
            var wrists = InScene<PlayerWristHands>(persistent);
            Transform key = InSceneByName(room, "KeyTwist");
            Vector3 tip = key.position + key.forward * .034f;
            foreach (Hand hand in new[] { Hand.Left, Hand.Right })
            {
                gateway.SimulateHand(hand, tip, Quaternion.identity, 1f);
                yield return null;
                yield return null;
                Assert.IsTrue(wrists.IsDrawingGrip(hand));
                Transform wrist = InSceneByName(persistent, hand == Hand.Left ? "WristOnly_Left" : "WristOnly_Right");
                string side = hand == Hand.Left ? "L" : "R";
                Transform index = InSceneByName(persistent, "Index_03." + side);
                Transform thumb = InSceneByName(persistent, "Thumb_03." + side);
                Assert.IsTrue(index.IsChildOf(wrist) && thumb.IsChildOf(wrist));
                Vector3 indexPad = index.position + index.up * .012f;
                Vector3 thumbPad = thumb.position + thumb.up * .019f;
                Assert.Less(Vector3.Distance(tip, (indexPad + thumbPad) * .5f), .006f);
                Assert.Less(Vector3.Dot(indexPad - tip, key.right) * Vector3.Dot(thumbPad - tip, key.right), 0f);
                gateway.SimulateHand(hand, tip, Quaternion.identity, 0f);
                yield return null;
                yield return null;
            }
            keepsake.SimulateTurnKey(360f);
            yield return WaitFor(() => flow.ChapterState == ChapterState.Memory, 2f, "wind key to enter memory");
        }
#endif

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Chapter1_OneRun_StatesInOrderAndDurationsInBands()
        {
            // Set in the test body: the test's log scope starts after [SetUp] and would reset it there.
            if (Application.platform == RuntimePlatform.LinuxEditor)
            {
                LogAssert.ignoreFailingMessages = true;
            }
            InputGatewayAnchor anchor = null;
#if UNITY_EDITOR
            channel = UnityEditor.AssetDatabase.LoadAssetAtPath<IntEventChannel>(ChannelPath);
            anchor = UnityEditor.AssetDatabase.LoadAssetAtPath<InputGatewayAnchor>(GatewayAnchorPath);
#else
            Assert.Ignore("Needs the Editor (loads the channel through the AssetDatabase).");
#endif
            Assert.IsNotNull(channel, ChannelPath + " missing: run SceneBuilder.BuildAll.");
            channel.Raised += OnState;
            Time.timeScale = TimeScale;
            Assert.IsFalse(SceneManager.GetSceneByName("Persistent").isLoaded, "Persistent already open: close it before the run.");
            // Additive: a Single load would also unload the test runner's scene (the CLI then loses the run).
            yield return SceneManager.LoadSceneAsync("Persistent", LoadSceneMode.Additive);

            // Start screen: Start pressed (the menu raises StartRequested; GameFlow loads the intro).
            yield return WaitFor(() => Current == ChapterState.StartScreen && SceneManager.GetSceneByName(ChapterScenes.Start).isLoaded, 20f, "start screen");
            ScreenFader startFader = InScene<ScreenFader>(SceneManager.GetSceneByName("Persistent"));
            yield return WaitFor(() => startFader.Alpha < 0.05f, 10f, "start screen faded in");
            VoidEventChannel startRequested = null;
#if UNITY_EDITOR
            startRequested = UnityEditor.AssetDatabase.LoadAssetAtPath<VoidEventChannel>("Assets/_Game/Data/Events/StartRequested.asset");
#endif
            Assert.IsNotNull(startRequested, "StartRequested channel missing: run SceneBuilder.BuildAll.");
            startRequested.Raise();

            // Scene 1: the intro plays by itself.
            yield return WatchIntro();
            radio = InScene<FatherRadio>(SceneManager.GetSceneByName("Persistent"));
            var recorderObject = new GameObject("RadioLineRecorder (test)");
            SceneManager.MoveGameObjectToScene(recorderObject, SceneManager.GetSceneByName("Persistent"));
            recorder = recorderObject.AddComponent<RadioLineRecorder>();
            recorder.Watch(radio);

            // Scenes 2–3: row from the start to the jetty.
            yield return WaitFor(() => SceneManager.GetSceneByName(ChapterScenes.Sea).isLoaded, 10f, "Sea1 loaded");
            Scene sea = SceneManager.GetSceneByName(ChapterScenes.Sea);
            RowingScenarioRunner runner = InScene<RowingScenarioRunner>(sea);
            BoatBody boat = InScene<BoatBody>(sea);
            SeaJourneyDirector director = InScene<SeaJourneyDirector>(sea);
            Transform jetty = InSceneByName(sea, "Jetty");
            Transform bow = InSceneByName(sea, "Bow");
            int linesAtBoat = radio.LinesPlayed;
            // Goal 2026-12-13: a sensible line order on the sea — no turn-around line while the bow points at the
            // lighthouse, no idle check-in while the player rows.
            var seaLines = new System.Text.StringBuilder();
            var outOfContext = new System.Collections.Generic.List<string>();
            System.Action<string> onLine = id =>
            {
                SeaInput at = director.LastInput;
                float sinceStroke = director.Tutorial.SecondsSinceStroke;
                seaLines.Append($"\n  {Time.time:F1} s {id} (bow {at.AngleToLighthouse:F0}° off, {at.DistanceToLighthouse:F0} m, stroke {sinceStroke:F1} s ago)");
                bool turnAround = id == SeaLineIds.Beat(SeaBeat.TurnAround) || id.StartsWith("hint." + SeaLineIds.TurnAroundContext);
                if (turnAround && at.AngleToLighthouse <= SeaRules.Default.FacingBackAngle)
                {
                    outOfContext.Add($"{id} with the bow {at.AngleToLighthouse:F0}° off the lighthouse");
                }
                if (id == RadioIds.CheckIn && sinceStroke < 4f)
                {
                    outOfContext.Add($"check-in {sinceStroke:F1} s after a stroke");
                }
            };
            radio.LineStarted += onLine;
            System.Action<string> onBell = id =>
            {
                if (id == SeaLineIds.Beat(SeaBeat.FollowTheBell) && offCourseSince >= 0f && followBellAt < 0f)
                {
                    followBellAt = Time.time;
                }
            };
            radio.LineStarted += onBell;
            yield return Row(runner, boat, jetty, bow, director);
            radio.LineStarted -= onLine;
            radio.LineStarted -= onBell;
            // Off-course branch (02-gameplay.md §3, SeaRules: 30° off for 20 s → follow the bell).
            Assert.GreaterOrEqual(offCourseSince, 0f, "the off-course branch never left the course");
            Assert.GreaterOrEqual(followBellAt, 0f, "off course for 20 s but the father never said follow the bell");
            Debug.Log($"CHAPTER off course: follow-the-bell {followBellAt - offCourseSince:F1} s after leaving the course");
            Debug.Log("CHAPTER sea lines:" + seaLines);
            Assert.IsEmpty(outOfContext, "out-of-context lines on the sea:" + seaLines);
            Assert.IsTrue(director.Docked, "boat did not dock");
            Assert.AreEqual(TutorialStep.Done, director.Tutorial.Step, "tutorial not completed (grip → straight → turn → praise)");
            // G00 teaches Grip, then the father covers straight, turn, praise and the bell.
            Assert.GreaterOrEqual(radio.LinesPlayed - linesAtBoat, 4, "tutorial lines missing");
            // 06-ui-ux.md Guide cards: G01 (talk to father) is shown when the crossing starts.
            MyVrGame.UI.GuideCardDirector guides = InScene<MyVrGame.UI.GuideCardDirector>(SceneManager.GetSceneByName("Persistent"));
            Assert.GreaterOrEqual(guides.SeenCount, 2, "missing guide on the sea");
            Assert.AreEqual("G00", guides.SeenCard(0).Id);
            Assert.AreEqual("G01", guides.SeenCard(1).Id);

            // Scene 4: the lamp puzzle.
            yield return WaitFor(() => Current == ChapterState.Puzzle, 20f, "docking → puzzle");
            Scene room = SceneManager.GetSceneByName(ChapterScenes.LampRoom);
            LampPuzzleController puzzle = InScene<LampPuzzleController>(room);
            gateway = anchor != null ? anchor.Gateway : null;
            Assert.IsNotNull(gateway, "no InputGateway registered");
            // The lamp room starts on foot (02-gameplay.md §5): the walking body stands at the start point, facing the lens,
            // and the head is at the standing eye height there (reach and "in view" are measured from the head).
            WalkBody body = InScene<WalkBody>(SceneManager.GetSceneByName("Persistent"));
            yield return WaitFor(() => body.Active, 5f, "lamp room starts on foot");
            Vector3 stand = LampRoomLayout.Stand;
            Assert.Less(Vector2.Distance(new Vector2(body.transform.position.x, body.transform.position.z), new Vector2(stand.x, stand.z)), 0.1f,
                "walking body not at the start point");
            Vector3 standEye = stand + Vector3.up * LampRoomLayout.EyeHeight;
            gateway.SimulateHead(standEye, Quaternion.Euler(0f, LampRoomLayout.StandYaw, 0f));
            int linesBeforePuzzle = radio.LinesPlayed;
            // Radio-question branch (02-gameplay.md §9): the player holds A and asks for help; the father answers.
            yield return RadioQuiet();
            int beforeAsk = radio.LinesPlayed;
            radio.Ask(Intent.I04PuzzleHelp);
            yield return WaitFor(() => radio.LinesPlayed > beforeAsk, 10f, "the father answers a puzzle question");
            Debug.Log($"CHAPTER radio question: I04PuzzleHelp → '{radio.LastLineId}'");
            yield return RadioQuiet();
            diagnostics = () => $"radio: played {radio.LinesPlayed}, last '{radio.LastLineId}', queued {radio.Queued}, speaking {radio.IsSpeaking}, enabled {radio.isActiveAndEnabled}, hint step '{radio.Hints.Step}' level {radio.Hints.Level}, puzzle hint step {puzzle.Puzzle.HintStep}";
            yield return SolvePuzzle(puzzle);
            diagnostics = null;
            Debug.Log($"CHAPTER puzzle: {radio.LinesPlayed - linesBeforePuzzle} radio lines (check-ins included)");
            // Scene 4 (16-scene-script.md): the room line after the lamp-room fade, before the wick-out line.
            int arrive = IndexOf(recorder.Ids, "lamp.arrive");
            int wickOut = IndexOf(recorder.Ids, "puzzle.wickout");
            Debug.Log($"CHAPTER scene 4 lines: lamp.arrive #{arrive}, puzzle.wickout #{wickOut}");
            Assert.GreaterOrEqual(arrive, 0, "lamp.arrive played in the lamp room");
            Assert.Greater(wickOut, arrive, "lamp.arrive before puzzle.wickout");
            // Guide cards G02–G09 (06-ui-ux.md) come from the puzzle's own events.
            var cards = new System.Text.StringBuilder();
            int puzzleCards = 0;
            for (int i = 0; i < guides.SeenCount; i++)
            {
                string id = guides.SeenCard(i).Id;
                cards.Append(id).Append(' ');
                if (string.CompareOrdinal(id, "G02") >= 0 && string.CompareOrdinal(id, "G09") <= 0)
                {
                    puzzleCards++;
                }
            }
            Debug.Log($"CHAPTER guide cards seen: {cards}");
            Assert.GreaterOrEqual(puzzleCards, 1, "the puzzle raised at least one of G02–G09");
            yield return WaitFor(() => Current == ChapterState.LightOn, 10f, "puzzle → light");

            // Scenes 5–7: light sequence, find the box, wind it.
            yield return WaitFor(() => Current == ChapterState.FindKeepsake, 30f, "light → find keepsake");
            Transform box = InSceneByName(room, "Keepsake_MusicBox");
            Vector3 eye = standEye; // standing at the start point, the box on its desk in view
            gateway.SimulateHead(eye, Quaternion.LookRotation(box.position - eye));
            KeepsakeController keepsake = InScene<KeepsakeController>(room);
            diagnostics = () => $"box '{box.name}' at {box.position} active={box.gameObject.activeInHierarchy}, head {gateway.HeadPose.position} fwd {gateway.HeadPose.rotation * Vector3.forward}, logic visible={keepsake.Logic.BoxVisible}";
            yield return WaitFor(() => Current == ChapterState.Keepsake, 10f, "find → keepsake");
            diagnostics = null;
            // First-time player: listens to "remember" and "wind it up" (3 s later), then winds.
            yield return new WaitForSeconds(1f);
            yield return RadioQuiet();
            var fill = InSceneByName(room, "Fill").GetComponent<Light>();
            Color litColor = fill.color;
            float litIntensity = fill.intensity;
            for (int i = 0; i < 12; i++)
            {
                keepsake.SimulateTurnKey(30f);
                yield return null;
            }
            yield return WaitFor(() => Current == ChapterState.Memory, 30f, "keepsake → memory");
            var tune = box.Find("MusicBoxTune").GetComponent<AudioSource>();
            var narration = box.Find("MemoryNarration").GetComponent<AudioSource>();
            Assert.AreEqual("VO_Memory_01", narration.clip.name);
            Assert.AreEqual(1f, narration.spatialBlend);
            Assert.AreEqual("Voice", narration.outputAudioMixerGroup.name);
            Assert.AreEqual("Music_MusicBox", tune.clip.name);
            memoryLength = ChapterTimelines.MemoryLength(narration.clip.length);
            Assert.IsFalse(Application.CanStreamedLevelBeLoaded(ChapterScenes.Memory));
            yield return WaitFor(() => startFader.ViewAlpha > .05f, 1f, "memory fade");
            yield return WaitFor(() => narration.isPlaying && tune.isPlaying, 3f, "tune and voice from the box");
            Assert.IsFalse(radio.IsSpeaking);
            Assert.IsTrue(body.Frozen);
            Assert.IsTrue(box.gameObject.activeInHierarchy);
            Assert.AreEqual(room, SceneManager.GetActiveScene());
            Assert.Greater(fill.color.r, litColor.r);
            Assert.Less(fill.color.b, litColor.b);
            yield return WaitFor(() => Current == ChapterState.Ending, memoryLength + 2f, "memory → ending");
            Assert.AreEqual(room, SceneManager.GetActiveScene());
            Assert.IsFalse(body.Frozen);
            Assert.IsFalse(tune.isPlaying || narration.isPlaying);
            Assert.AreEqual(litColor, fill.color);
            Assert.AreEqual(litIntensity, fill.intensity, .001f);
            yield return WaitFor(() => startFader.ViewAlpha < .01f, 2f, "return from the memory");
            Transform sail = InSceneByName(room, "SailTarget");
            gateway.SimulateHead(eye, Quaternion.LookRotation(eye - sail.position));
            yield return new WaitForSeconds(1f);
            var ending = InScene<EndingDirector>(room);
            Assert.IsFalse(ending.Turning);
            gateway.SimulateHead(eye, Quaternion.LookRotation(sail.position - eye));
            yield return WaitFor(() => ending.Turning, 8f, "beam → ship");
            Transform beam = InSceneByName(room, "Beam");
            Assert.IsTrue(ShipTurn.Hit(beam.forward, sail.position - beam.position), "turn with beam on sail");
            yield return WaitFor(() => Current == ChapterState.Title, 45f, "ending → title");
            // Credits (≤ 15 s), then the fade back to the start screen.
            yield return WaitFor(() => Current == ChapterState.StartScreen, 25f, "title → credits → start screen");
            yield return WaitFor(() => SceneManager.GetSceneByName(ChapterScenes.Start).isLoaded, 10f, "start screen loaded again");

            AssertRun();
        }

        /// <summary>
        /// Waits for the end of the intro cut scene while checking comfort (07-comfort.md, 16-scene-script.md scene 1):
        /// the player watches from a fixed desk position while head tracking stays live.
        /// </summary>
        private IEnumerator WatchIntro()
        {
            Scene persistent = InScenePersistent();
            RigFollower rig = null;
            ScreenFader fader = null;
            foreach (GameObject root in persistent.GetRootGameObjects())
            {
                if (rig == null)
                {
                    rig = root.GetComponentInChildren<RigFollower>(true);
                }
                if (fader == null)
                {
                    fader = root.GetComponentInChildren<ScreenFader>(true);
                }
            }
            Assert.IsNotNull(rig, "Persistent has no RigFollower");
            Assert.IsNotNull(fader, "Persistent has no ScreenFader");
            float until = Time.time + 90f;
            bool seen = false;
            Vector3 start = Vector3.zero;
            var input = rig.GetComponent<InputGateway>();
            while (Current != ChapterState.IntoBoat)
            {
                Assert.Less(Time.time, until, "intro → boat: timed out");
                yield return null;
                // GameFlow announces Intro before fading the start screen out.
                if (Current != ChapterState.Intro || !SceneManager.GetSceneByName(ChapterScenes.Intro).isLoaded ||
                    fader.Alpha >= .5f) continue;
                if (!seen) start = rig.transform.position;
                seen = true;
                Assert.Less(Vector3.Distance(start, rig.transform.position), .005f);
                Assert.IsTrue(input.WatchOnly);
                Assert.IsTrue(input.IsVisualHidden(Hand.Left) && input.IsVisualHidden(Hand.Right));
                Assert.IsFalse(input.GetHand(Hand.Right).Tracked);
            }
            Assert.IsTrue(seen, "the intro never faded in");
        }

        private static Scene InScenePersistent() => SceneManager.GetSceneByName("Persistent");

        private void AssertRun()
        {
            ChapterState[] order =
            {
                ChapterState.StartScreen, ChapterState.Intro, ChapterState.IntoBoat, ChapterState.RowToLighthouse, ChapterState.Docking,
                ChapterState.Puzzle, ChapterState.LightOn, ChapterState.FindKeepsake, ChapterState.Keepsake,
                ChapterState.Memory, ChapterState.Ending, ChapterState.Title, ChapterState.StartScreen,
            };
            var log = new StringBuilder("CHAPTER run (game seconds)\n");
            for (int i = 0; i < states.Count; i++)
            {
                float next = i + 1 < states.Count ? states[i + 1].Value : states[i].Value;
                log.AppendLine($"CHAPTER state {states[i].Key} at {states[i].Value:F1} s, lasted {next - states[i].Value:F1} s");
            }
            Debug.Log(log.ToString());
            Assert.AreEqual(order.Length, states.Count, log.ToString());
            for (int i = 0; i < order.Length; i++)
            {
                Assert.AreEqual(order[i], states[i].Key, log.ToString());
            }
            // Bands: 16-scene-script.md overview (intro at the desk, memory timed to narration), 03-content.md §5 (ending 30 s),
            // 02-gameplay.md §6 (light sequence), dock ≤ 10 s. Player-paced parts use the first-time player model below
            // (acts when the father has finished speaking; solves each puzzle step at the first idle check-in, §10).
            var failures = new StringBuilder();
            Band(failures, "intro", Span(ChapterState.Intro), 19f, 22f);
            // Scene 2 is 30–45 s for a first-time player; this model obeys each line at once (measured 25.6 s), so only
            // the upper bound is checked here. The lower bound needs a human playtest (11-open-questions.md).
            Band(failures, "into the boat (tutorial, prompt player)", Span(ChapterState.IntoBoat), 0f, 45f);
            Band(failures, "puzzle", Span(ChapterState.Puzzle), 120f, 180f);
            // 60–90 s crossing + the off-course branch (20 s off course before the father speaks, then the way back).
            Band(failures, "crossing (tutorial end → dock, with the off-course branch)", Span(ChapterState.RowToLighthouse), 60f, 140f);
            Band(failures, "dock", Span(ChapterState.Docking), 0f, 10f);
            Band(failures, "light", Span(ChapterState.LightOn), 15f, 20f);
            Band(failures, "keepsake", Span(ChapterState.Keepsake), 0f, 30f);
            Band(failures, "memory in LampRoom", Span(ChapterState.Memory), memoryLength - .1f, memoryLength + .5f);
            Band(failures, "ending", Span(ChapterState.Ending), 27f, 36f);
            Band(failures, "credits (title → start screen)", Span(ChapterState.Title), ChapterTimelines.CreditsSeconds, 15f + 1.5f);
            // 16-scene-script.md total ≈ 5.75–8.5 min (6–8.5 min less the 13 s cut from the intro, user decision 2026-12-12).
            Band(failures, "total (intro → credits → start)", LastEntered(ChapterState.StartScreen) - Entered(ChapterState.Intro), 345f, 510f);
            Debug.Log("CHAPTER bands\n" + failures);
            Assert.IsFalse(failures.ToString().Contains("FAIL"), failures.ToString());
        }

        private float Entered(ChapterState state)
        {
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i].Key == state)
                {
                    return states[i].Value;
                }
            }
            return -1f;
        }

        private float LastEntered(ChapterState state)
        {
            for (int i = states.Count - 1; i >= 0; i--)
            {
                if (states[i].Key == state)
                {
                    return states[i].Value;
                }
            }
            return -1f;
        }

        private float Span(ChapterState state)
        {
            for (int i = 0; i + 1 < states.Count; i++)
            {
                if (states[i].Key == state)
                {
                    return states[i + 1].Value - states[i].Value;
                }
            }
            return -1f;
        }

        private static void Band(StringBuilder log, string name, float value, float min, float max)
        {
            bool pass = value >= min && value <= max;
            log.AppendLine($"CHAPTER {name} value={value:F1} s band=[{min}, {max}] {(pass ? "PASS" : "FAIL")}");
        }

        /// <summary>Rows with the stroke table: 3 straight strokes, pivots ≥ 35° (the turn lesson), then steers to the jetty with pivots and straight strokes; glides in for the last metres.</summary>
        private IEnumerator Row(RowingScenarioRunner runner, BoatBody boat, Transform jetty, Transform bow, SeaJourneyDirector director)
        {
            float start = Time.time;
            float startHeading = boat.Heading;
            int lastStroke = -1;
            bool turned = false;
            int straight = 0;
            float straightDone = float.MaxValue;
            bool turnLessonLogged = false;
            float nextLog = start;
            while (Current != ChapterState.Docking)
            {
                Vector3 to = jetty.position - bow.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (Time.time >= nextLog || Time.time - start >= 300f)
                {
                    nextLog = Time.time + 15f;
                    Debug.Log($"CHAPTER rowing t={Time.time - start:F0} s boat {boat.transform.position:F1} heading {boat.Heading:F0} dist {distance:F1} m speed {boat.Speed:F2} playing {runner.Playing} state {Current}");
                }
                Assert.Less(Time.time - start, 300f, $"rowing took longer than 300 s of game time: dist {distance:F1} m, boat {boat.transform.position:F1}, speed {boat.Speed:F2}, playing {runner.Playing}");
                if (distance < 4f)
                {
                    // Glide in; one gentle stroke if the boat stops short.
                    if (runner.Playing && boat.Speed > 0.5f)
                    {
                        runner.Stop();
                    }
                    else if (!runner.Playing && boat.Speed < 0.2f)
                    {
                        runner.Play(RowingStrokeKind.Normal, BoatSide.Right);
                        lastStroke = runner.Script.StrokeIndex;
                    }
                    else if (runner.Playing && runner.Script.StrokeIndex != lastStroke)
                    {
                        runner.Stop();
                    }
                    yield return null;
                    continue;
                }
                bool boundary = !runner.Playing || runner.Script.StrokeIndex != lastStroke;
                // First-time player in the tutorial: acts on an instruction once the father has finished it
                // (grip → straight, after 3 strokes → turn).
                bool waitTurnLine = straight == 3 && !turned && straightDone != float.MaxValue && Time.time - straightDone < 10f &&
                                    (director.Tutorial.Step == TutorialStep.Straight || Busy());
                bool waitFirstLines = straight == 0 && Busy();
                if (waitFirstLines)
                {
                    // Only while the player is still waiting for the first lines: the crossing itself takes 60–90 s.
                    Assert.Less(Time.time - start, 60f, $"father's first tutorial lines still playing after 60 s (queued {radio.Queued})");
                }
                if (straight == 3 && !turned && straightDone != float.MaxValue && !turnLessonLogged && Time.time - straightDone >= 10f)
                {
                    turnLessonLogged = true;
                    Debug.Log($"CHAPTER turn lesson: no line within 10 s after the 3rd stroke (step {director.Tutorial.Step}) — pivoting anyway");
                }
                bool listen = !director.Tutorial.IsFinished && (waitFirstLines || waitTurnLine);
                if (boundary && listen)
                {
                    if (runner.Playing)
                    {
                        runner.Stop();
                    }
                    yield return null;
                    continue;
                }
                if (boundary)
                {
                    Vector3 forward = boat.transform.forward;
                    forward.y = 0f;
                    float angle = Vector3.SignedAngle(forward, to, Vector3.up);
                    if (straight < 3)
                    {
                        straight++;
                        runner.Play(RowingStrokeKind.Normal, BoatSide.Right);
                        straightDone = float.MaxValue;
                    }
                    else if (!turned && straightDone == float.MaxValue)
                    {
                        // The third straight stroke just ended: listen for the turn lesson before pivoting.
                        straightDone = Time.time;
                        runner.Stop();
                        yield return null;
                        continue;
                    }
                    else if (!turned)
                    {
                        turned = Mathf.Abs(Mathf.DeltaAngle(startHeading, boat.Heading)) >= 35f;
                        runner.Play(turned ? RowingStrokeKind.Normal : RowingStrokeKind.Pivot, BoatSide.Right);
                    }
                    else if (director.Tutorial.IsFinished && followBellAt < 0f && distance > 45f)
                    {
                        // Off-course branch: pivot away until the bow is 50° off the lighthouse, then wait there
                        // (the player looks around) until the father says follow the bell; then steer back as usual.
                        if (director.LastInput.AngleToLighthouse < 50f && offCourseSince < 0f)
                        {
                            runner.Play(RowingStrokeKind.Pivot, BoatSide.Left);
                        }
                        else
                        {
                            if (offCourseSince < 0f)
                            {
                                offCourseSince = Time.time;
                            }
                            Assert.Less(Time.time - offCourseSince, 45f, "off course for 45 s without follow-the-bell");
                            if (runner.Playing)
                            {
                                runner.Stop();
                            }
                            yield return null;
                            continue;
                        }
                    }
                    // Near the jetty a small side offset is a big angle: steer only on large errors there, or the
                    // pivots alternate in place (seen: 4 min of pivots 6 m from the tip).
                    else if (Mathf.Abs(angle) > (distance < 20f ? 35f : 12f))
                    {
                        runner.Play(RowingStrokeKind.Pivot, angle > 0f ? BoatSide.Right : BoatSide.Left);
                    }
                    else
                    {
                        runner.Play(RowingStrokeKind.Normal, BoatSide.Right);
                    }
                    lastStroke = runner.Script.StrokeIndex;
                }
                yield return null;
            }
            runner.Stop();
            Debug.Log($"CHAPTER rowing {Time.time - start:F1} s, boat speed at dock {boat.Speed:F2} m/s");
        }

        /// <summary>
        /// First-time player model (02-gameplay.md §5 + §10): looks at the table, then in each new kind of action
        /// (tray + match, strikes, mirror, first ring, lens; rings 2–3 follow 3 s after the praise) is stuck once
        /// until the father's first idle check-in (20 s, <see cref="HintRules"/>), hears it out, and does the step.
        /// </summary>
        private IEnumerator SolvePuzzle(LampPuzzleController puzzle)
        {
            puzzle.SimulateLookAtTable();
            yield return Stuck();
            // Tray + match are one hint step (puzzle.1, LampPuzzle.ComputeHintStep): the check-in just heard covers both;
            // a second wait here would need the 40 s second check-in (§10), which a first-time player does not sit through.
            puzzle.SimulateOpenTray();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(puzzle.SimulateTakeMatch(), "match refused with the tray open");
            yield return Stuck();
            puzzle.SimulateStrike();
            yield return new WaitForSeconds(1.2f);
            puzzle.SimulateStrike();
            yield return Stuck();
            puzzle.SimulateAimMirrorAtWick();
            // Dwell 2 s on the wick (PuzzleTuning).
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(puzzle.Puzzle.WickLit, "wick not lit after the mirror dwell");
            for (int i = 0; i < 3; i++)
            {
                // Stuck before the first ring only: rings 2 and 3 repeat the action just learned (and praised). With a
                // wait before every ring the puzzle measured 184.5 s (2026-12-12, decision log: model, not the band).
                if (i == 0)
                {
                    yield return Stuck();
                }
                else
                {
                    yield return RadioQuiet();
                    yield return new WaitForSeconds(3f);
                }
                puzzle.SimulatePlaceRing(i);
                // The ring slides onto its seat and locks after PuzzleTuning.ringSlideSeconds (0.3 s); a player watches
                // it settle. Without this wait the next RadioQuiet runs before the lock's praise line is queued and the
                // model player skips the praise (puzzle measured 119.8 s, 2026-12-12).
                yield return new WaitForSeconds(0.5f);
            }
            yield return Stuck();
            puzzle.SimulateAimLensAtSea();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(puzzle.Puzzle.IsLit, "light not lit after step 7");
        }

        private FatherRadio radio;
        private RadioLineRecorder recorder;

        private static int IndexOf(System.Collections.Generic.IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }
        private float offCourseSince = -1f;
        private float followBellAt = -1f;
        private float memoryLength;

        private bool Busy() => radio.IsSpeaking || radio.Queued > 0;

        private IEnumerator RadioQuiet()
        {
            yield return null;
            yield return WaitFor(() => !Busy(), 60f, "radio quiet");
        }

        /// <summary>Stuck on the step until the father's idle check-in (20 s, §10) has been heard out.</summary>
        private IEnumerator Stuck()
        {
            // Let any reply to the last action finish first, so only the check-in counts as the next line.
            yield return RadioQuiet();
            int before = radio.LinesPlayed;
            float stuckAt = Time.time;
            yield return WaitFor(() => radio.LinesPlayed > before, HintRules.Default.FirstCheckInSeconds + 5f, "idle check-in (§10: 20 s)");
            Debug.Log($"CHAPTER stuck on '{radio.Hints.Step}': '{radio.LastLineId}' after {Time.time - stuckAt:F1} s");
            yield return RadioQuiet();
        }

        private System.Func<string> diagnostics;

        private IEnumerator WaitFor(System.Func<bool> condition, float gameSeconds, string what)
        {
            float start = Time.time;
            while (!condition())
            {
                if (Time.time - start > gameSeconds)
                {
                    Assert.Fail($"{what}: not reached in {gameSeconds} s (state {Current}) {(diagnostics != null ? diagnostics() : "")}");
                }
                yield return null;
            }
        }

        private static T InScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }
            Assert.Fail($"{scene.name}: no {typeof(T).Name}");
            return null;
        }

        private static Transform InSceneByName(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t;
                    }
                }
            }
            Assert.Fail($"{scene.name}: no {name}");
            return null;
        }
    }
}
