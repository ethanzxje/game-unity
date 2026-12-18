using MyVrGame.Core.Flow;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    /// <summary>
    /// Chapter 1 demo flow (02-gameplay.md "Demo flow (GameFlow states)"): every transition, the scene action it asks
    /// GameFlow for, and the signals each state ignores.
    /// </summary>
    public sealed class ChapterFlowTests
    {
        private ChapterFlow flow;

        [SetUp]
        public void SetUp()
        {
            flow = new ChapterFlow();
        }

        private ChapterTransition Drive(params ChapterSignal[] signals)
        {
            ChapterTransition last = default;
            foreach (ChapterSignal s in signals)
            {
                last = flow.Handle(s);
            }
            return last;
        }

        [Test]
        public void New_StateIsNone()
        {
            Assert.AreEqual(ChapterState.None, flow.State);
        }

        [Test]
        public void Start_FromNone_LoadsStartScreen()
        {
            ChapterTransition t = flow.Handle(ChapterSignal.Start);
            Assert.IsTrue(t.Changed);
            Assert.AreEqual(ChapterState.StartScreen, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual(ChapterScenes.Start, t.Scene);
            Assert.AreEqual(ChapterFlow.ChapterFadeSeconds, t.FadeSeconds, 1e-6f);
        }

        [Test]
        public void StartPressed_FromStartScreen_LoadsIntro()
        {
            flow.Handle(ChapterSignal.Start);
            ChapterTransition t = flow.Handle(ChapterSignal.StartPressed);
            Assert.IsTrue(t.Changed);
            Assert.AreEqual(ChapterState.Intro, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual("Intro", t.Scene, "the real-time cut scene (user decision 2026-12-14)");
        }

        [Test]
        public void NewJourney_FromMemory_ReplaysTheFirstIntro()
        {
            // Review 2026-12-14: New Journey in the pause menu went around ChapterFlow (state stuck at Memory).
            DriveToMemory();
            ChapterTransition t = flow.Handle(ChapterSignal.NewJourney);
            Assert.IsTrue(t.Changed);
            Assert.AreEqual(ChapterState.Intro, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual(ChapterScenes.Intro, t.Scene);
            Assert.Greater(t.FadeSeconds, 0f);
        }

        [TestCase(ChapterState.Intro, ChapterScenes.Intro)]
        [TestCase(ChapterState.IntoBoat, ChapterScenes.Sea)]
        [TestCase(ChapterState.RowToLighthouse, ChapterScenes.Sea)]
        [TestCase(ChapterState.Docking, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.Puzzle, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.LightOn, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.FindKeepsake, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.Keepsake, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.Memory, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.Ending, ChapterScenes.LampRoom)]
        [TestCase(ChapterState.Title, ChapterScenes.LampRoom)]
        public void RestartCheckpoint_ReloadsTheCurrentSceneThroughItsEntry(ChapterState state, string scene)
        {
            flow.JumpTo(state);
            var change = flow.Handle(ChapterSignal.RestartCheckpoint);
            Assert.AreEqual(SceneAction.Load, change.Action);
            Assert.AreEqual(scene, change.Scene);
            Assert.Greater(change.FadeSeconds, 0f);
            if (scene == ChapterScenes.LampRoom) Assert.AreEqual(ChapterState.Docking, flow.State);
            flow.Handle(ChapterSignal.SceneReady);
            Assert.AreEqual(ChapterFlow.EntryStateFor(scene), flow.State);
        }

        [Test]
        public void NewJourney_OnStartScreenOrBeforeStart_Ignored()
        {
            Assert.IsFalse(flow.Handle(ChapterSignal.NewJourney).Changed);
            flow.Handle(ChapterSignal.Start);
            Assert.IsFalse(flow.Handle(ChapterSignal.NewJourney).Changed);
            Assert.AreEqual(ChapterState.StartScreen, flow.State);
        }

        [Test]
        public void CreditsFinished_FromTitle_FadesBackToStartScreen()
        {
            // Goal 2026-12-13: intro → title → credits → back to start, one unbroken run.
            DriveToMemory();
            Drive(ChapterSignal.MemoryFinished, ChapterSignal.EndingFinished);
            ChapterTransition t = flow.Handle(ChapterSignal.CreditsFinished);
            Assert.IsTrue(t.Changed);
            Assert.AreEqual(ChapterState.StartScreen, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual(ChapterScenes.Start, t.Scene);
            Assert.Greater(t.FadeSeconds, 0f);
            Assert.IsTrue(flow.Handle(ChapterSignal.StartPressed).Changed, "a new run can start from the start screen");
            Assert.AreEqual(ChapterState.Intro, flow.State);
        }

        [Test]
        public void IntroFinished_FromIntro_LoadsSea1()
        {
            ChapterTransition t = Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished);
            Assert.AreEqual(ChapterState.IntoBoat, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual(ChapterScenes.Sea, t.Scene);
            // 02-gameplay.md §4: the jump effect fades to black in 0.5 s.
            Assert.AreEqual(0.5f, t.FadeSeconds, 1e-6f);
        }

        [Test]
        public void TutorialFinished_FromIntoBoat_StaysInSea()
        {
            ChapterTransition t = Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished, ChapterSignal.TutorialFinished);
            Assert.AreEqual(ChapterState.RowToLighthouse, flow.State);
            Assert.IsTrue(t.Changed);
            Assert.AreEqual(SceneAction.None, t.Action);
        }

        [Test]
        public void BoatDocked_FromRowToLighthouse_LoadsLampRoomWithJumpFade()
        {
            ChapterTransition t = Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished, ChapterSignal.TutorialFinished,
                ChapterSignal.BoatDocked);
            Assert.AreEqual(ChapterState.Docking, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual(ChapterScenes.LampRoom, t.Scene);
            Assert.AreEqual(ChapterFlow.JumpFadeSeconds, t.FadeSeconds, 1e-6f);
        }

        [Test]
        public void DevStartRoute_Puzzle_DocksIntoLampRoomThenPuzzle()
        {
            // User 2026-12-12: a test build opens at the puzzle through the normal docking transition.
            Assert.IsTrue(ChapterFlow.DevStartRoute(ChapterState.Puzzle, out ChapterState jumpTo, out ChapterSignal via));
            flow.JumpTo(jumpTo);
            ChapterTransition t = flow.Handle(via);
            Assert.AreEqual(ChapterState.Docking, flow.State);
            Assert.AreEqual(SceneAction.Load, t.Action);
            Assert.AreEqual(ChapterScenes.LampRoom, t.Scene);
            flow.Handle(ChapterSignal.SceneReady);
            Assert.AreEqual(ChapterState.Puzzle, flow.State);
        }

        [Test]
        public void DevStartRoute_None_HasNoRoute()
        {
            Assert.IsFalse(ChapterFlow.DevStartRoute(ChapterState.None, out _, out _));
        }

        [Test]
        public void BoatDocked_DuringTutorial_StillDocks()
        {
            // A player who rows straight to the jetty skips the rest of the tutorial; docking still works.
            Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished, ChapterSignal.BoatDocked);
            Assert.AreEqual(ChapterState.Docking, flow.State);
        }

        [Test]
        public void SceneReady_FromDocking_StartsPuzzle()
        {
            ChapterTransition t = Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished, ChapterSignal.TutorialFinished,
                ChapterSignal.BoatDocked, ChapterSignal.SceneReady);
            Assert.AreEqual(ChapterState.Puzzle, flow.State);
            Assert.AreEqual(SceneAction.None, t.Action);
        }

        [Test]
        public void LightIsLit_FromPuzzle_GoesToLightOn()
        {
            DriveToPuzzle();
            ChapterTransition t = flow.Handle(ChapterSignal.LightIsLit);
            Assert.AreEqual(ChapterState.LightOn, flow.State);
            Assert.AreEqual(SceneAction.None, t.Action);
        }

        [Test]
        public void LightSequenceFinished_FromLightOn_GoesToFindKeepsake()
        {
            DriveToPuzzle();
            Drive(ChapterSignal.LightIsLit, ChapterSignal.LightSequenceFinished);
            Assert.AreEqual(ChapterState.FindKeepsake, flow.State);
        }

        [Test]
        public void KeepsakeSeen_FromFindKeepsake_GoesToKeepsake()
        {
            DriveToPuzzle();
            Drive(ChapterSignal.LightIsLit, ChapterSignal.LightSequenceFinished, ChapterSignal.KeepsakeSeen);
            Assert.AreEqual(ChapterState.Keepsake, flow.State);
        }

        [Test]
        public void KeepsakeOpened_FromKeepsake_StartsMemoryInLampRoom()
        {
            DriveToPuzzle();
            ChapterTransition t = Drive(ChapterSignal.LightIsLit, ChapterSignal.LightSequenceFinished,
                ChapterSignal.KeepsakeSeen, ChapterSignal.KeepsakeOpened);
            Assert.AreEqual(ChapterState.Memory, flow.State);
            Assert.AreEqual(SceneAction.None, t.Action);
            Assert.IsNull(t.Scene);
            Assert.AreEqual(0f, t.FadeSeconds);
        }

        [Test]
        public void MemoryFinished_FromMemory_ContinuesInLampRoom()
        {
            DriveToMemory();
            ChapterTransition t = flow.Handle(ChapterSignal.MemoryFinished);
            Assert.AreEqual(ChapterState.Ending, flow.State);
            Assert.AreEqual(SceneAction.None, t.Action);
            Assert.IsNull(t.Scene);
        }

        [Test]
        public void EndingFinished_FromEnding_ShowsTitle()
        {
            DriveToMemory();
            Drive(ChapterSignal.MemoryFinished, ChapterSignal.EndingFinished);
            Assert.AreEqual(ChapterState.Title, flow.State);
        }

        [Test]
        public void Handle_SignalNotForState_IsIgnored()
        {
            flow.Handle(ChapterSignal.Start);
            flow.Handle(ChapterSignal.StartPressed);
            ChapterTransition t = flow.Handle(ChapterSignal.LightIsLit);
            Assert.IsFalse(t.Changed);
            Assert.AreEqual(SceneAction.None, t.Action);
            Assert.AreEqual(ChapterState.Intro, flow.State);
        }

        [Test]
        public void Handle_EveryStateIgnoresUnrelatedSignals()
        {
            // Exactly one signal (two for IntoBoat: TutorialFinished and BoatDocked) moves each state on.
            ChapterSignal[] all = (ChapterSignal[])System.Enum.GetValues(typeof(ChapterSignal));
            foreach (ChapterState state in (ChapterState[])System.Enum.GetValues(typeof(ChapterState)))
            {
                int moves = 0;
                foreach (ChapterSignal s in all)
                {
                    if (s == ChapterSignal.NewJourney || s == ChapterSignal.RestartCheckpoint)
                    {
                        continue; // Player-requested loads are checked below.
                    }
                    var f = new ChapterFlow();
                    f.JumpTo(state);
                    if (f.Handle(s).Changed)
                    {
                        moves++;
                    }
                }
                int expected = state == ChapterState.IntoBoat ? 2 : 1;
                Assert.AreEqual(expected, moves, $"state {state}");
                var nj = new ChapterFlow();
                nj.JumpTo(state);
                bool inChapter = state != ChapterState.None && state != ChapterState.StartScreen;
                Assert.AreEqual(inChapter, nj.Handle(ChapterSignal.NewJourney).Changed, $"New Journey from {state}");
                if (inChapter) Assert.AreEqual(ChapterState.Intro, nj.State);
                nj.JumpTo(state);
                Assert.AreEqual(inChapter, nj.Handle(ChapterSignal.RestartCheckpoint).Changed, $"Restart from {state}");
            }
        }

        [Test]
        public void Start_WhenAlreadyRunning_IsIgnored()
        {
            Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished);
            Assert.IsFalse(flow.Handle(ChapterSignal.Start).Changed);
            Assert.AreEqual(ChapterState.IntoBoat, flow.State);
        }

        [Test]
        public void EntryStateFor_ChapterScenes_ReturnsTheirFirstState()
        {
            Assert.AreEqual(ChapterState.Intro, ChapterFlow.EntryStateFor(ChapterScenes.Intro));
            Assert.AreEqual(ChapterState.StartScreen, ChapterFlow.EntryStateFor(ChapterScenes.Start));
            Assert.AreEqual(ChapterState.IntoBoat, ChapterFlow.EntryStateFor(ChapterScenes.Sea));
            Assert.AreEqual(ChapterState.Puzzle, ChapterFlow.EntryStateFor(ChapterScenes.LampRoom));
            Assert.AreEqual(ChapterState.None, ChapterFlow.EntryStateFor("RowingPool"));
        }

        [Test]
        public void Changed_RaisesStateChangedWithFromAndTo()
        {
            ChapterState from = ChapterState.Title;
            ChapterState to = ChapterState.Title;
            flow.StateChanged += (a, b) => { from = a; to = b; };
            flow.Handle(ChapterSignal.Start);
            Assert.AreEqual(ChapterState.None, from);
            Assert.AreEqual(ChapterState.StartScreen, to);
        }

        private void DriveToPuzzle()
        {
            Drive(ChapterSignal.Start, ChapterSignal.StartPressed, ChapterSignal.IntroFinished, ChapterSignal.TutorialFinished,
                ChapterSignal.BoatDocked, ChapterSignal.SceneReady);
        }

        private void DriveToMemory()
        {
            DriveToPuzzle();
            Drive(ChapterSignal.LightIsLit, ChapterSignal.LightSequenceFinished, ChapterSignal.KeepsakeSeen,
                ChapterSignal.KeepsakeOpened);
        }

        // Bug 2026-12-12: playing RowingPool started the chapter and loaded the intro over it.
        [Test]
        public void StartStateFor_NonChapterSceneOpen_ChapterDoesNotRun()
        {
            ChapterFlow.StartStateFor("RowingPool", out bool runs);
            Assert.IsFalse(runs);
        }

        [Test]
        public void StartStateFor_NothingOpen_ChapterStartsAtStartScreen()
        {
            ChapterState state = ChapterFlow.StartStateFor("", out bool runs);
            Assert.IsTrue(runs);
            Assert.AreEqual(ChapterState.StartScreen, state);
        }

        [Test]
        public void StartStateFor_LampRoomOpen_JoinsAtPuzzle()
        {
            ChapterState state = ChapterFlow.StartStateFor(ChapterScenes.LampRoom, out bool runs);
            Assert.IsTrue(runs);
            Assert.AreEqual(ChapterState.Puzzle, state);
        }

        [Test]
        public void IsContentScene_TestRunnerInitSceneWithBuildIndex_IsNotContent()
        {
            // Regression: in the Editor the runner's InitTestScene gets a build index (6 here); adopting it as content
            // stopped the chapter from starting (Chapter1ScenarioTests "state None").
            Assert.IsFalse(ChapterFlow.IsContentScene("InitTestScene2d78898a-685d-453f-bb4a-cb2a0fc533fc", 6));
        }

        [Test]
        public void IsContentScene_GameSceneInBuildList_IsContent()
        {
            Assert.IsTrue(ChapterFlow.IsContentScene("RowingPool", 4));
        }

        [Test]
        public void IsContentScene_ChapterSceneWithoutBuildIndex_IsContent()
        {
            Assert.IsTrue(ChapterFlow.IsContentScene(ChapterScenes.LampRoom, -1));
        }

        [Test]
        public void IsContentScene_UnknownSceneWithoutBuildIndex_IsNotContent()
        {
            Assert.IsFalse(ChapterFlow.IsContentScene("Untitled", -1));
        }
    }
}
