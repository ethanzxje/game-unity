using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Scene 9 (03-content.md §5): when the chapter reaches Ending, a ship heading for the reef turns away, sounds its
    /// horn twice, the father says why the light matters and his last line, the radio fades and the title appears
    /// (<see cref="ChapterTimelines.Ending"/>, 30 s); then <c>endingFinished</c>. The ship moves on rails (no physics);
    /// the player's view is never moved. 0 allocations per frame.
    /// </summary>
    public sealed class EndingDirector : MonoBehaviour
    {
        public const string ShipLine = "ending.ship";
        public const string LastLine = "ending.last";

        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private VoidEventChannel endingFinished;
        [SerializeField] private VoidEventChannel radioFadeRequested;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private Transform ship;
        [SerializeField] private float shipSpeed = 3f;
        [SerializeField] private float turnDegrees = 70f;
        [SerializeField] private float turnSeconds = 8f;
        [SerializeField] private AudioSource horn;
        [SerializeField] private AudioSource music;
        [SerializeField] private GameObject title;

        private CueTimeline timeline;
        private bool running;
        private bool done;
        private float startYaw;
        private float turnStart = -1f;

        public bool IsRunning => running;
        public bool IsFinished => done;
        public float PlayTime => timeline == null ? 0f : timeline.Time;

        private void Awake()
        {
            timeline = ChapterTimelines.Ending();
            timeline.Fired += OnCue;
            if (title != null)
            {
                title.SetActive(false);
            }
            if (ship != null)
            {
                startYaw = ship.eulerAngles.y;
            }
        }

        private void OnEnable()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised += OnState;
            }
        }

        private void OnDisable()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised -= OnState;
            }
        }

        private void OnState(int state)
        {
            if ((ChapterState)state == ChapterState.Ending && !running && !done)
            {
                running = true;
                if (music != null)
                {
                    music.Play();
                }
            }
        }

        private void Update()
        {
            if (!running)
            {
                return;
            }
            float dt = Time.deltaTime;
            timeline.Advance(dt);
            if (ship != null)
            {
                if (turnStart >= 0f)
                {
                    float yaw = ShipTurn.Yaw(startYaw, startYaw + turnDegrees, timeline.Time - turnStart, turnSeconds);
                    ship.rotation = Quaternion.Euler(0f, yaw, 0f);
                }
                ship.position += ship.forward * (shipSpeed * dt);
            }
            if (timeline.Finished)
            {
                running = false;
                done = true;
                if (endingFinished != null)
                {
                    endingFinished.Raise();
                }
            }
        }

        private void OnCue(Cue cue)
        {
            switch (cue.Id)
            {
                case ChapterTimelines.ShipTurns:
                    turnStart = cue.Time;
                    break;
                case ChapterTimelines.Horn1:
                case ChapterTimelines.Horn2:
                    if (horn != null)
                    {
                        horn.Play();
                    }
                    break;
                case ChapterTimelines.EndingLine:
                    Line(ShipLine);
                    break;
                case ChapterTimelines.LastLine:
                    Line(LastLine);
                    break;
                case ChapterTimelines.RadioFade:
                    if (radioFadeRequested != null)
                    {
                        radioFadeRequested.Raise();
                    }
                    break;
                case ChapterTimelines.Title:
                    if (title != null)
                    {
                        title.SetActive(true);
                    }
                    break;
            }
        }

        private void Line(string id)
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raise(id);
            }
        }
    }
}
