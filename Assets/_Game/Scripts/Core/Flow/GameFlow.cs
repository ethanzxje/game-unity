using System;
using System.Collections;
using MyVrGame.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// The only owner of scene changes (lint CS011). Lives in the persistent scene; loads one content scene at a time
    /// additively (plus at most one overlay on top of it, the 360° memory), always behind the <see cref="ScreenFader"/>.
    /// With <c>runChapter</c> on it hosts the Chapter 1 state machine (<see cref="ChapterFlow"/>): the game's event
    /// channels (intro finished, boat docked, light is lit, keepsake opened, memory finished …) become
    /// <see cref="ChapterSignal"/>s, and the transition's scene action is executed here. The current state is
    /// broadcast on <c>chapterStateChanged</c> (int = <see cref="ChapterState"/>) for the scene directors.
    /// Other systems may still request a plain scene change through <c>loadSceneRequested</c>.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private ScreenFader fader;
        [SerializeField] private StringEventChannel loadSceneRequested;
        [SerializeField] private StringEventChannel sceneLoaded;
        [Tooltip("Scene loaded at start when no content scene is open yet and the chapter does not run (empty = stay).")]
        [SerializeField] private string firstScene = "";

        [Header("Chapter 1")]
        [Tooltip("Run the Chapter 1 flow from the intro (or from the state of an already open chapter scene).")]
        [SerializeField] private bool runChapter;
        [Tooltip("Development builds and the Editor only: start the chapter here instead of the intro (Puzzle = straight into the lamp room through the docking transition). Keep None; set only for a test build and reset afterwards.")]
        [SerializeField] private ChapterState devStartAt = ChapterState.None;
        [SerializeField] private IntEventChannel chapterStateChanged;
        [Tooltip("Raised when a state's scene change has been applied (while the screen is black), or at once when there is none: world changes that must not be seen (hiding the room for the memory) listen here.")]
        [SerializeField] private IntEventChannel chapterStateApplied;
        [SerializeField] private VoidEventChannel introFinished;
        [SerializeField] private VoidEventChannel tutorialFinished;
        [SerializeField] private VoidEventChannel boatDocked;
        [SerializeField] private VoidEventChannel lightIsLit;
        [SerializeField] private VoidEventChannel lightSequenceFinished;
        [SerializeField] private VoidEventChannel keepsakeSeen;
        [SerializeField] private VoidEventChannel keepsakeOpened;
        [SerializeField] private VoidEventChannel memoryFinished;
        [SerializeField] private VoidEventChannel endingFinished;
        [Tooltip("The credits after the title are over: fade back to the start screen.")]
        [SerializeField] private VoidEventChannel creditsFinished;
        [Tooltip("Pause menu → New Journey while the chapter runs: back to the start screen through ChapterFlow.")]
        [SerializeField] private VoidEventChannel newJourneyRequested;
        [Tooltip("Start pressed on the start screen.")]
        [SerializeField] private VoidEventChannel startRequested;
        [Tooltip("Cut fades inside a scene (the intro's viewpoint cuts): 1 = to black, 0 = back to clear. Ignored while a scene change runs.")]
        [SerializeField] private FloatEventChannel cutFadeRequested;
        [Tooltip("Cut fade duration, s (ChapterTimelines.CutFadeSeconds).")]
        [SerializeField] private float cutFadeSeconds = 0.4f;

        private readonly ChapterFlow chapter = new ChapterFlow();
        private Action onIntro, onTutorial, onDocked, onLit, onLightDone, onSeen, onOpened, onMemory, onEnding, onCredits, onStartPressed, onNewJourney;
        private string currentScene = "";
        private string overlayScene = "";
        private bool busy;
        private Action<float> onCutFade;
        private Coroutine cutFade;

        /// <summary>True while a scene change (delay, fade, unload, load) is running.</summary>
        public bool IsBusy => busy;

        /// <summary>Name of the active content scene, empty when none.</summary>
        public string CurrentScene => currentScene;

        /// <summary>Name of the overlay scene on top of the content scene, empty when none.</summary>
        public string OverlayScene => overlayScene;

        /// <summary>Current Chapter 1 state (None when the chapter does not run).</summary>
        public ChapterState ChapterState => chapter.State;

        private void Awake()
        {
            onIntro = () => Signal(ChapterSignal.IntroFinished);
            onTutorial = () => Signal(ChapterSignal.TutorialFinished);
            onDocked = () => Signal(ChapterSignal.BoatDocked);
            onLit = () => Signal(ChapterSignal.LightIsLit);
            onLightDone = () => Signal(ChapterSignal.LightSequenceFinished);
            onSeen = () => Signal(ChapterSignal.KeepsakeSeen);
            onOpened = () => Signal(ChapterSignal.KeepsakeOpened);
            onMemory = () => Signal(ChapterSignal.MemoryFinished);
            onEnding = () => Signal(ChapterSignal.EndingFinished);
            onCredits = () => Signal(ChapterSignal.CreditsFinished);
            onNewJourney = () => Signal(ChapterSignal.NewJourney);
            onStartPressed = () => Signal(ChapterSignal.StartPressed);
            onCutFade = OnCutFade;
        }

        private void OnEnable()
        {
            if (loadSceneRequested != null)
            {
                loadSceneRequested.Raised += Load;
            }
            Subscribe(introFinished, onIntro, true);
            Subscribe(tutorialFinished, onTutorial, true);
            Subscribe(boatDocked, onDocked, true);
            Subscribe(lightIsLit, onLit, true);
            Subscribe(lightSequenceFinished, onLightDone, true);
            Subscribe(keepsakeSeen, onSeen, true);
            Subscribe(keepsakeOpened, onOpened, true);
            Subscribe(memoryFinished, onMemory, true);
            Subscribe(endingFinished, onEnding, true);
            Subscribe(creditsFinished, onCredits, true);
            Subscribe(newJourneyRequested, onNewJourney, true);
            Subscribe(startRequested, onStartPressed, true);
            if (cutFadeRequested != null)
            {
                cutFadeRequested.Raised += onCutFade;
            }
        }

        private void OnDisable()
        {
            if (loadSceneRequested != null)
            {
                loadSceneRequested.Raised -= Load;
            }
            Subscribe(introFinished, onIntro, false);
            Subscribe(tutorialFinished, onTutorial, false);
            Subscribe(boatDocked, onDocked, false);
            Subscribe(lightIsLit, onLit, false);
            Subscribe(lightSequenceFinished, onLightDone, false);
            Subscribe(keepsakeSeen, onSeen, false);
            Subscribe(keepsakeOpened, onOpened, false);
            Subscribe(memoryFinished, onMemory, false);
            Subscribe(endingFinished, onEnding, false);
            Subscribe(creditsFinished, onCredits, false);
            Subscribe(newJourneyRequested, onNewJourney, false);
            Subscribe(startRequested, onStartPressed, false);
            if (cutFadeRequested != null)
            {
                cutFadeRequested.Raised -= onCutFade;
            }
        }

        /// <summary>
        /// A cut inside the current scene: fade to <paramref name="alpha"/> (the scene moves its viewpoint while black).
        /// A scene change owns the fader, so a cut request during one is ignored; a newer cut replaces an older one.
        /// </summary>
        private void OnCutFade(float alpha)
        {
            if (busy || fader == null)
            {
                return;
            }
            if (cutFade != null)
            {
                StopCoroutine(cutFade);
            }
            cutFade = StartCoroutine(fader.FadeTo(Mathf.Clamp01(alpha), cutFadeSeconds));
        }

        private static void Subscribe(VoidEventChannel channel, Action handler, bool add)
        {
            if (channel == null)
            {
                return;
            }
            if (add)
            {
                channel.Raised += handler;
            }
            else
            {
                channel.Raised -= handler;
            }
        }

        private void Start()
        {
            // Play pressed with a content scene already open next to the persistent one: adopt it (fast iteration).
            // Only game scenes count, never the test runner's init scene (ChapterFlow.IsContentScene).
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                bool content = ChapterFlow.IsContentScene(s.name, s.buildIndex);
                if (s != gameObject.scene && s.isLoaded && content)
                {
                    currentScene = s.name;
                    SceneManager.SetActiveScene(s);
                    break;
                }
            }
            if (currentScene.Length > 0)
            {
                // A non-chapter scene (RowingPool, test beds) plays on its own: the chapter must not load over it.
                ChapterState entry = ChapterFlow.StartStateFor(currentScene, out bool chapterRuns);
                runChapter &= chapterRuns;
                if (runChapter)
                {
                    chapter.JumpTo(entry);
                    Broadcast();
                    RaiseApplied(chapter.State);
                }
                StartCoroutine(fader.FadeTo(0f));
                return;
            }
            if (runChapter)
            {
                if (Debug.isDebugBuild && ChapterFlow.DevStartRoute(devStartAt, out ChapterState jumpTo, out ChapterSignal via))
                {
                    Debug.Log($"GameFlow: development start at {devStartAt} (via {jumpTo} + {via}).");
                    chapter.JumpTo(jumpTo);
                    Signal(via);
                    return;
                }
                Signal(ChapterSignal.Start);
                return;
            }
            if (string.IsNullOrEmpty(firstScene))
            {
                StartCoroutine(fader.FadeTo(0f));
                return;
            }
            Load(firstScene);
        }

        /// <summary>
        /// Feed a chapter signal (the channels above call this; tests and scripted scenarios may call it directly).
        /// Ignored while the chapter does not run or the signal does not fit the current state.
        /// </summary>
        public void Signal(ChapterSignal signal)
        {
            if (!runChapter && signal != ChapterSignal.Start)
            {
                return;
            }
            ChapterTransition t = chapter.Handle(signal);
            if (!t.Changed)
            {
                return;
            }
            Broadcast();
            if (t.Action == SceneAction.None)
            {
                RaiseApplied(t.To);
            }
            switch (t.Action)
            {
                case SceneAction.Load:
                case SceneAction.PushOverlay:
                case SceneAction.PopOverlay:
                    if (busy)
                    {
                        Debug.LogWarning($"GameFlow: chapter {t.From} -> {t.To} while a scene change runs; queued after it.");
                    }
                    StartCoroutine(ChapterRoutine(t));
                    break;
            }
        }

        /// <summary>Test seam: run the chapter from <paramref name="state"/> without loading anything.</summary>
        public void SimulateChapterState(ChapterState state)
        {
            runChapter = true;
            chapter.JumpTo(state);
            Broadcast();
            RaiseApplied(state);
        }

        private void RaiseApplied(ChapterState state)
        {
            if (chapterStateApplied != null)
            {
                chapterStateApplied.Raise((int)state);
            }
        }

        private void Broadcast()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raise((int)chapter.State);
            }
        }

        private IEnumerator ChapterRoutine(ChapterTransition t)
        {
            while (busy)
            {
                yield return null;
            }
            busy = true;
            if (cutFade != null)
            {
                // The scene change takes the fader over from a running cut fade.
                StopCoroutine(cutFade);
                cutFade = null;
            }
            if (t.DelaySeconds > 0f)
            {
                yield return new WaitForSeconds(t.DelaySeconds);
            }
            yield return fader.FadeTo(1f, t.FadeSeconds);
            if (t.Action == SceneAction.Load)
            {
                yield return UnloadOverlay();
                yield return SwapContent(t.Scene);
            }
            else if (t.Action == SceneAction.PushOverlay)
            {
                yield return LoadAdditive(t.Scene);
                if (SceneManager.GetSceneByName(t.Scene).isLoaded)
                {
                    overlayScene = t.Scene;
                }
            }
            else
            {
                yield return UnloadOverlay();
            }
            RaiseApplied(t.To);
            yield return fader.FadeTo(0f, t.FadeSeconds);
            busy = false;
            if (t.Action == SceneAction.Load)
            {
                RaiseLoaded(currentScene);
                Signal(ChapterSignal.SceneReady);
            }
        }

        /// <summary>Change to <paramref name="sceneName"/> behind a fade. Ignored (with a warning) while busy.</summary>
        public void Load(string sceneName)
        {
            if (busy)
            {
                Debug.LogWarning($"GameFlow: '{sceneName}' requested while a scene change is running; ignored.");
                return;
            }
            StartCoroutine(LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            busy = true;
            yield return fader.FadeTo(1f);
            yield return UnloadOverlay();
            yield return SwapContent(sceneName);
            yield return fader.FadeTo(0f);
            busy = false;
            RaiseLoaded(currentScene);
        }

        private void RaiseLoaded(string sceneName)
        {
            if (sceneLoaded != null && sceneName.Length > 0)
            {
                sceneLoaded.Raise(sceneName);
            }
        }

        private IEnumerator SwapContent(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName) == false)
            {
                // Not in the build list: stay where we are, visibly, instead of leaving the player in black.
                Debug.LogError($"GameFlow: scene '{sceneName}' is not in the build list (run the scene builder).");
                yield break;
            }
            if (currentScene.Length > 0)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(currentScene);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
                currentScene = "";
            }
            yield return LoadAdditive(sceneName);
            if (SceneManager.GetSceneByName(sceneName).isLoaded)
            {
                currentScene = sceneName;
            }
        }

        private IEnumerator LoadAdditive(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName) == false)
            {
                Debug.LogError($"GameFlow: scene '{sceneName}' is not in the build list (run the scene builder).");
                yield break;
            }
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            while (load != null && !load.isDone)
            {
                yield return null;
            }
            // RenderSettings (sky, fog, ambient) belong to the active scene: the newest scene is shown.
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
        }

        private IEnumerator UnloadOverlay()
        {
            if (overlayScene.Length == 0)
            {
                yield break;
            }
            AsyncOperation unload = SceneManager.UnloadSceneAsync(overlayScene);
            while (unload != null && !unload.isDone)
            {
                yield return null;
            }
            overlayScene = "";
            if (currentScene.Length > 0)
            {
                SceneManager.SetActiveScene(SceneManager.GetSceneByName(currentScene));
            }
        }
    }
}
