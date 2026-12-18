using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>Wait for the player to see the ship and for the beam to cross the sail before starting scene 9.</summary>
    public sealed class EndingDirector : MonoBehaviour
    {
        public const string ShipLine = "ending.ship";
        public const string LastLine = "ending.last";

        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private VoidEventChannel endingFinished;
        [SerializeField] private VoidEventChannel radioFadeRequested;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private Transform ship;
        [SerializeField] private Transform sail;
        [SerializeField] private Transform beam;
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private AudioSource distantHorn;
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
        private bool called;
        private float approach;
        private float musicVolume;

        public bool Turning => turnStart >= 0f;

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
                if (music != null) musicVolume = music.volume;
            }
        }

        private void Update()
        {
            if (!running)
            {
                return;
            }
            float dt = Time.deltaTime;
            if (!Turning)
            {
                var gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
                bool looking = gateway == null || sail == null || ShipTurn.InView(gateway.HeadPose, sail.position);
                if (!looking && !called && distantHorn != null)
                {
                    distantHorn.Play();
                    called = true;
                }
                if (looking) approach += dt;
                bool hit = beam != null && beam.gameObject.activeInHierarchy && sail != null &&
                    ShipTurn.Hit(beam.forward, sail.position - beam.position);
                if (!ShipTurn.Ready(looking, hit, approach))
                {
                    if (looking && ship != null) ship.position += ship.forward * (shipSpeed * dt);
                    return;
                }
                if (distantHorn != null) distantHorn.Stop();
                if (music != null)
                {
                    music.volume = musicVolume * ShipTurn.MusicLevel(0f);
                    music.Play();
                }
                timeline.Advance(0f);
            }
            // Follow the clip clock through frame hitches. A missing or muted source cannot stall the credits.
            if (music != null && music.isPlaying) timeline.SeekTo(music.time);
            else timeline.Advance(dt);
            if (music != null) music.volume = musicVolume * ShipTurn.MusicLevel(timeline.Time);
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
                if (music != null) music.Stop();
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
