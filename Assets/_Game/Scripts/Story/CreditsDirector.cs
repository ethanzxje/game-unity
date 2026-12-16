using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// After the title (chapter state Title): shows the credits pages in the world next to the title card
    /// (<see cref="ChapterTimelines.Credits"/>, at most 15 s: the team, then the CC-BY sound credits), then raises
    /// <c>creditsFinished</c> once; <c>GameFlow</c> fades back to the start screen. The view is never moved. Pause
    /// (focus loss) stops the timeline. 0 allocations per frame.
    /// </summary>
    public sealed class CreditsDirector : MonoBehaviour
    {
        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private VoidEventChannel creditsFinished;
        [SerializeField] private BoolEventChannel pauseChanged;
        [Tooltip("Credits page 1: the team.")]
        [SerializeField] private GameObject teamPage;
        [Tooltip("Credits page 2: sound credits (CC-BY authors).")]
        [SerializeField] private GameObject soundPage;

        private CueTimeline timeline;
        private System.Action<int> onState;
        private System.Action<bool> onPause;
        private bool running;
        private bool paused;
        private bool done;
        private int startFrame = -1;

        public bool IsRunning => running;
        public bool IsFinished => done;
        public float PlayTime => timeline == null ? 0f : timeline.Time;

        private void Awake()
        {
            timeline = ChapterTimelines.Credits();
            timeline.Fired += OnCue;
            onState = OnState;
            onPause = OnPause;
            Show(teamPage, false);
            Show(soundPage, false);
        }

        private void OnEnable()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised += onState;
            }
            if (pauseChanged != null)
            {
                pauseChanged.Raised += onPause;
            }
        }

        private void OnDisable()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised -= onState;
            }
            if (pauseChanged != null)
            {
                pauseChanged.Raised -= onPause;
            }
        }

        private void OnState(int state)
        {
            if ((ChapterState)state == ChapterState.Title && !running && !done)
            {
                running = true;
                startFrame = Time.frameCount;
            }
        }

        private void OnPause(bool value)
        {
            paused = value;
        }

        private void Update()
        {
            if (!running || paused)
            {
                return;
            }
            // The frame the title state was entered: its deltaTime passed before the credits began. Counting it ended the
            // credits up to one frame early (11.99 s < CreditsSeconds after a long scene-change frame; bug 2026-12-16,
            // caught by Chapter1ScenarioTests credits band). Only the cues at 0 s fire on that frame.
            timeline.Advance(Time.frameCount == startFrame ? 0f : Time.deltaTime);
            if (timeline.Finished)
            {
                running = false;
                done = true;
                if (creditsFinished != null)
                {
                    creditsFinished.Raise();
                }
            }
        }

        private void OnCue(Cue cue)
        {
            switch (cue.Id)
            {
                case ChapterTimelines.CreditsTeam:
                    Show(teamPage, true);
                    Show(soundPage, false);
                    break;
                case ChapterTimelines.CreditsSound:
                    Show(teamPage, false);
                    Show(soundPage, true);
                    break;
            }
        }

        private static void Show(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on)
            {
                go.SetActive(on);
            }
        }
    }
}
