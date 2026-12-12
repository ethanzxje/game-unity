using MyVrGame.Controls;
using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Plays the Chapter 1 intro as a cut scene built in Unity (16-scene-script.md scene 1, user decision 2026-12-12):
    /// fixed viewpoints joined by fades, seen in third person; the player only looks and listens. Runs
    /// <see cref="ChapterTimelines.Intro"/> on game time: a FadeOut / FadeIn cue asks <c>GameFlow</c> for a cut fade
    /// (<c>cutFadeRequested</c>, 1 = black, 0 = clear); a shot cue moves the viewpoint (the seat the rig follows) only
    /// while the screen is black (<see cref="CutSceneMath.CutsHappenInBlack"/>). The head stays tracked; the camera
    /// never moves in view. The child figure lifts the radio (an object moves), the radio clicks, static, the father's
    /// three lines from the radio, the floor cracks, then the jump into the boat (black, thud, light pulse). Raises
    /// <c>finished</c> once at the end (48 s). Pause (focus loss) stops the timeline. 0 allocations per frame.
    /// </summary>
    public sealed class IntroDirector : MonoBehaviour
    {
        [SerializeField] private FloatEventChannel cutFadeRequested;
        [SerializeField] private VoidEventChannel finished;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private BoolEventChannel pauseChanged;

        [Header("Viewpoints (the rig follows the seat on 'viewpoint')")]
        [SerializeField] private Transform viewpoint;
        [Tooltip("Pose of the viewpoint for the room shot (third person, the child at the desk).")]
        [SerializeField] private Transform shotRoom;
        [Tooltip("Pose of the viewpoint for the floor-crack shot.")]
        [SerializeField] private Transform shotCrack;

        [Header("Actors")]
        [SerializeField] private Transform radio;
        [SerializeField] private Transform radioOnDesk;
        [SerializeField] private Transform radioInHand;
        [SerializeField] private float radioLiftSeconds = 1.2f;
        [Tooltip("Floor crack stages in order (0 = intact): stage 0 shown at start, each later stage after the crack cue.")]
        [SerializeField] private GameObject[] crackStages = new GameObject[0];
        [Tooltip("Seconds between crack stages after the crack cue.")]
        [SerializeField] private float crackStageSeconds = 0.6f;

        [Header("Audio")]
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource ambience;
        [Tooltip("3D source on the radio: click, static, the father's lines.")]
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioClip radioClick;
        [SerializeField] private AudioClip radioStatic;
        [SerializeField] private AudioClip[] lines = new AudioClip[0];
        [SerializeField] private AudioClip woodCrack;
        [SerializeField] private AudioClip jumpThud;

        private CueTimeline timeline;
        private System.Action<bool> onPause;
        private bool paused;
        private bool done;
        private bool lifting;
        private float liftTime;
        private int crackStage;
        private bool cracking;
        private float crackTimer;

        public float PlayTime => timeline == null ? 0f : timeline.Time;
        public bool IsFinished => done;

        /// <summary>Index of the crack stage shown (tests).</summary>
        public int CrackStage => crackStage;

        private void Awake()
        {
            timeline = ChapterTimelines.Intro();
            timeline.Fired += OnCue;
            onPause = OnPause;
        }

        private void OnEnable()
        {
            if (pauseChanged != null)
            {
                pauseChanged.Raised += onPause;
            }
        }

        private void OnDisable()
        {
            if (pauseChanged != null)
            {
                pauseChanged.Raised -= onPause;
            }
        }

        private void Start()
        {
            ShowCrackStage(0);
            if (radio != null && radioOnDesk != null)
            {
                radio.SetPositionAndRotation(radioOnDesk.position, radioOnDesk.rotation);
            }
            StartAudio();
        }

        private void OnPause(bool value)
        {
            paused = value;
            SetAudioPaused(value);
        }

        private void Update()
        {
            if (done || paused)
            {
                return;
            }
            // Same per-frame cap as the fader (ScreenFader.MaxFadeStep): after a hitch frame the timeline cannot run ahead
            // of the cut fade, so a viewpoint cut never lands before the screen is black.
            float dt = Mathf.Min(Time.deltaTime, Core.Flow.ScreenFader.MaxFadeStep);
            timeline.Advance(dt);
            if (lifting)
            {
                liftTime += dt;
                float k = CutSceneMath.Ease(liftTime, radioLiftSeconds);
                if (radio != null && radioOnDesk != null && radioInHand != null)
                {
                    radio.SetPositionAndRotation(Vector3.Lerp(radioOnDesk.position, radioInHand.position, k),
                        Quaternion.Slerp(radioOnDesk.rotation, radioInHand.rotation, k));
                }
                lifting = k < 1f;
            }
            if (cracking)
            {
                crackTimer -= dt;
                if (crackTimer <= 0f)
                {
                    ShowCrackStage(crackStage + 1);
                    crackTimer = crackStageSeconds;
                    cracking = crackStage + 1 < crackStages.Length;
                }
            }
            if (timeline.Finished)
            {
                done = true;
                if (finished != null)
                {
                    finished.Raise();
                }
            }
        }

        private void OnCue(Cue cue)
        {
            switch (cue.Id)
            {
                case ChapterTimelines.FadeOut:
                    Fade(1f);
                    break;
                case ChapterTimelines.FadeIn:
                    Fade(0f);
                    break;
                case ChapterTimelines.ShotRoom:
                    MoveViewpoint(shotRoom);
                    break;
                case ChapterTimelines.ShotCrack:
                    MoveViewpoint(shotCrack);
                    break;
                case ChapterTimelines.RadioPickUp:
                    lifting = true;
                    liftTime = 0f;
                    break;
                case ChapterTimelines.RadioClick:
                    PlayOn(voice, radioClick);
                    break;
                case ChapterTimelines.RadioStatic:
                    PlayOn(voice, radioStatic);
                    break;
                case ChapterTimelines.IntroLine1:
                    PlayLine(0);
                    break;
                case ChapterTimelines.IntroLine2:
                    PlayLine(1);
                    break;
                case ChapterTimelines.IntroLine3:
                    PlayLine(2);
                    break;
                case ChapterTimelines.WoodCrack:
                    PlayOn(sfx, woodCrack);
                    cracking = crackStages.Length > 1;
                    crackTimer = 0f;
                    break;
                case ChapterTimelines.JumpThud:
                    PlayOn(sfx, jumpThud);
                    break;
                case ChapterTimelines.JumpPulse:
                    if (hapticRequested != null)
                    {
                        hapticRequested.Raise(new HapticRequest(Hand.Left, 0.5f, 0.06f));
                        hapticRequested.Raise(new HapticRequest(Hand.Right, 0.5f, 0.06f));
                    }
                    break;
            }
        }

        private void Fade(float alpha)
        {
            if (cutFadeRequested != null)
            {
                cutFadeRequested.Raise(alpha);
            }
        }

        /// <summary>Viewpoint cut: only called by shot cues, which the timeline places inside a black fade.</summary>
        private void MoveViewpoint(Transform pose)
        {
            if (viewpoint != null && pose != null)
            {
                viewpoint.SetPositionAndRotation(pose.position, pose.rotation);
            }
        }

        private void ShowCrackStage(int index)
        {
            if (index >= crackStages.Length)
            {
                return;
            }
            crackStage = index;
            for (int i = 0; i < crackStages.Length; i++)
            {
                if (crackStages[i] != null)
                {
                    crackStages[i].SetActive(i == index);
                }
            }
        }

        private void PlayLine(int index)
        {
            if (index < lines.Length)
            {
                PlayOn(voice, lines[index]);
            }
        }

        private void StartAudio()
        {
            if (music != null && !music.isPlaying)
            {
                music.Play();
            }
            if (ambience != null && !ambience.isPlaying)
            {
                ambience.Play();
            }
        }

        private void SetAudioPaused(bool value)
        {
            Pause(music, value);
            Pause(ambience, value);
            Pause(voice, value);
            Pause(sfx, value);
        }

        private static void Pause(AudioSource source, bool value)
        {
            if (source == null)
            {
                return;
            }
            if (value)
            {
                source.Pause();
            }
            else
            {
                source.UnPause();
            }
        }

        private static void PlayOn(AudioSource source, AudioClip clip)
        {
            if (source != null && clip != null)
            {
                source.PlayOneShot(clip);
            }
        }
    }
}
