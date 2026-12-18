using MyVrGame.Controls;
using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>Single standing viewpoint. The scripted hands and radio share one pausable timeline.</summary>
    public sealed class IntroDirector : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel finished;
        [SerializeField] private BoolEventChannel pauseChanged;
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private IntroHandsDirector hands;
        private InputGateway locked;

        [Header("Audio")]
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource ambience;
        [Tooltip("3D source on the radio: click, static, the father's lines.")]
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip radioClick;
        [SerializeField] private AudioClip radioStatic;
        [SerializeField] private AudioClip[] lines = new AudioClip[0];

        private CueTimeline timeline;
        private System.Action<bool> onPause;
        private bool paused;
        private bool done;

        public float PlayTime => timeline == null ? 0f : timeline.Time;
        public bool IsFinished => done;

        private void Awake()
        {
            timeline = ChapterTimelines.Intro();
            timeline.Fired += OnCue;
            onPause = OnPause;
        }

        private void OnEnable()
        {
            LockInput();
            if (pauseChanged != null)
            {
                pauseChanged.Raised += onPause;
            }
        }

        private void LockInput()
        {
            InputGateway next = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (locked == next) return;
            if (locked != null) locked.WatchOnly = false;
            locked = next;
            if (locked != null) locked.WatchOnly = true;
        }

        private void OnDisable()
        {
            if (locked != null) locked.WatchOnly = false;
            locked = null;
            if (pauseChanged != null)
            {
                pauseChanged.Raised -= onPause;
            }
        }

        private void Start()
        {
            LockInput();
            StartAudio();
        }

        private void OnPause(bool value)
        {
            paused = value;
            SetAudioPaused(value);
        }

        private void Update()
        {
            LockInput();
            if (done || paused)
            {
                return;
            }
            timeline.Advance(Mathf.Min(Time.deltaTime, Core.Flow.ScreenFader.MaxFadeStep));
            if (hands != null) hands.Sample(timeline.Time);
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
                case ChapterTimelines.RadioClick:
                    PlayOn(voice, radioClick);
                    break;
                case ChapterTimelines.RadioStatic:
                    PlayOn(voice, radioStatic);
                    break;
                case ChapterTimelines.IntroLine1:
                    if (voice != null) voice.Stop();
                    PlayLine(0);
                    break;
                case ChapterTimelines.IntroLine2:
                    PlayLine(1);
                    break;
                case ChapterTimelines.IntroLine3:
                    PlayLine(2);
                    break;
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
