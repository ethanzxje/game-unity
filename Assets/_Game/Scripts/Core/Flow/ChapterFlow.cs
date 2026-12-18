using System;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Plain C# state machine of the Chapter 1 demo flow (02-gameplay.md "Demo flow"; table in
    /// docs/agent/chapter1-plan.md). It only decides: <see cref="GameFlow"/> executes the scene action it returns and is
    /// the only scene changer. A signal that does not belong to the current state is ignored (no change).
    /// </summary>
    public sealed class ChapterFlow
    {
        /// <summary>Fade out / in at a chapter change, s (07-comfort.md "Fade duration … chapter change").</summary>
        public const float ChapterFadeSeconds = 0.5f;

        /// <summary>The jump effect's fade to black, s (02-gameplay.md §4 "Jump fade to black").</summary>
        public const float JumpFadeSeconds = 0.5f;

        /// <summary>Fade from the credits back to the start screen, s (slower than a chapter change: the demo ends).</summary>
        public const float CreditsFadeSeconds = 1f;

        private ChapterState state = ChapterState.None;

        /// <summary>Raised with (from, to) on every change.</summary>
        public event Action<ChapterState, ChapterState> StateChanged;

        public ChapterState State => state;

        /// <summary>Name prefix of the Unity Test Framework's own scene; in the Editor the runner gives it a build index.</summary>
        public const string TestRunnerScenePrefix = "InitTestScene";

        /// <summary>
        /// Whether a scene open next to the persistent one at Play is game content that GameFlow adopts. The test
        /// runner's init scene is not, even with a build index (it gets one while PlayMode tests run in the Editor).
        /// </summary>
        public static bool IsContentScene(string sceneName, int buildIndex)
        {
            if (sceneName == null || sceneName.StartsWith(TestRunnerScenePrefix, System.StringComparison.Ordinal))
            {
                return false;
            }
            return buildIndex >= 0 || EntryStateFor(sceneName) != ChapterState.None;
        }

        /// <summary>
        /// Development start (user 2026-12-12: a test build that opens straight at the lamp-room puzzle, skipping the
        /// intro and the crossing): the state to jump to and the signal that then runs the normal transition into
        /// <paramref name="target"/> (scene load behind its fade, SceneReady, …). False for targets without a route.
        /// </summary>
        public static bool DevStartRoute(ChapterState target, out ChapterState jumpTo, out ChapterSignal signal)
        {
            switch (target)
            {
                case ChapterState.Puzzle:
                case ChapterState.Keepsake:
                    jumpTo = ChapterState.RowToLighthouse;
                    signal = ChapterSignal.BoatDocked;
                    return true;
                default:
                    jumpTo = ChapterState.None;
                    signal = ChapterSignal.Start;
                    return false;
            }
        }

        /// <summary>The state a chapter scene opens in (Editor: Play pressed with that scene already open).</summary>
        public static ChapterState EntryStateFor(string sceneName)
        {
            switch (sceneName)
            {
                case ChapterScenes.Start: return ChapterState.StartScreen;
                case ChapterScenes.Intro: return ChapterState.Intro;
                case ChapterScenes.Sea: return ChapterState.IntoBoat;
                case ChapterScenes.LampRoom: return ChapterState.Puzzle;
                default: return ChapterState.None;
            }
        }

        /// <summary>
        /// What Play does with the chapter when <paramref name="openScene"/> is already open next to the persistent scene
        /// ("" = none): none → start the chapter (intro); a chapter scene → join the chapter there; any other game
        /// scene (e.g. RowingPool, a test bed) → no chapter at all, so nothing loads over it.
        /// </summary>
        public static ChapterState StartStateFor(string openScene, out bool runs)
        {
            if (string.IsNullOrEmpty(openScene))
            {
                runs = true;
                return ChapterState.StartScreen;
            }
            ChapterState entry = EntryStateFor(openScene);
            runs = entry != ChapterState.None;
            return entry;
        }

        /// <summary>Set the state without a transition (adopting an open scene, tests).</summary>
        public void JumpTo(ChapterState value)
        {
            state = value;
        }

        /// <summary>Apply <paramref name="signal"/>; returns the transition (Changed = false when ignored).</summary>
        public ChapterTransition Handle(ChapterSignal signal)
        {
            // Re-enter via the same load and arrival cues, even at the checkpoint itself, to recreate stuck props.
            bool restart = signal == ChapterSignal.RestartCheckpoint;
            switch (state)
            {
                case ChapterState.None when signal == ChapterSignal.Start:
                    return Go(ChapterState.StartScreen, SceneAction.Load, ChapterScenes.Start, ChapterFadeSeconds);
                case not (ChapterState.None or ChapterState.StartScreen) when signal == ChapterSignal.NewJourney:
                case ChapterState.Intro when restart:
                case ChapterState.StartScreen when signal == ChapterSignal.StartPressed:
                    return Go(ChapterState.Intro, SceneAction.Load, ChapterScenes.Intro, ChapterFadeSeconds);
                case ChapterState.IntoBoat or ChapterState.RowToLighthouse when restart:
                case ChapterState.Intro when signal == ChapterSignal.IntroFinished:
                    // 15-video-360.md: the intro ends on the jump into the boat (0.5 s fade).
                    return Go(ChapterState.IntoBoat, SceneAction.Load, ChapterScenes.Sea, JumpFadeSeconds);
                case ChapterState.IntoBoat when signal == ChapterSignal.TutorialFinished:
                    return Go(ChapterState.RowToLighthouse, SceneAction.None);
                case ChapterState.Docking or ChapterState.Puzzle or ChapterState.LightOn or ChapterState.FindKeepsake
                    or ChapterState.Keepsake or ChapterState.Memory or ChapterState.Ending or ChapterState.Title when restart:
                case ChapterState.IntoBoat or ChapterState.RowToLighthouse when signal == ChapterSignal.BoatDocked:
                    return Go(ChapterState.Docking, SceneAction.Load, ChapterScenes.LampRoom, JumpFadeSeconds);
                case ChapterState.Docking when signal == ChapterSignal.SceneReady:
                    return Go(ChapterState.Puzzle, SceneAction.None);
                case ChapterState.Puzzle when signal == ChapterSignal.LightIsLit:
                    return Go(ChapterState.LightOn, SceneAction.None);
                case ChapterState.LightOn when signal == ChapterSignal.LightSequenceFinished:
                    return Go(ChapterState.FindKeepsake, SceneAction.None);
                case ChapterState.FindKeepsake when signal == ChapterSignal.KeepsakeSeen:
                    return Go(ChapterState.Keepsake, SceneAction.None);
                case ChapterState.Keepsake when signal == ChapterSignal.KeepsakeOpened:
                    return Go(ChapterState.Memory, SceneAction.None);
                case ChapterState.Memory when signal == ChapterSignal.MemoryFinished:
                    return Go(ChapterState.Ending, SceneAction.None);
                case ChapterState.Ending when signal == ChapterSignal.EndingFinished:
                    return Go(ChapterState.Title, SceneAction.None);
                case ChapterState.Title when signal == ChapterSignal.CreditsFinished:
                    // Goal 2026-12-13: after the title and the credits, fade back to the start screen (one unbroken run).
                    return Go(ChapterState.StartScreen, SceneAction.Load, ChapterScenes.Start, CreditsFadeSeconds);
                default:
                    return default;
            }
        }

        private ChapterTransition Go(ChapterState to, SceneAction action, string scene = null, float fade = 0f)
        {
            ChapterState from = state;
            state = to;
            StateChanged?.Invoke(from, to);
            return new ChapterTransition(from, to, action, scene, fade);
        }
    }
}
