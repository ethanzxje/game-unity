using MyVrGame.Controls;
using MyVrGame.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace MyVrGame.Story
{
    /// <summary>
    /// Plays a 360° video scene (15-video-360.md "Playback in the game"): the memory (the intro is the real-time cut
    /// scene, <see cref="IntroDirector"/>, user decision 2026-12-14; the Intro kind is kept but unused). A
    /// <see cref="VideoPlayer"/> renders into <c>RT_Video360</c>, shown by a runtime copy of the 360 skybox material; Unity
    /// plays the audio on the video's timeline (<see cref="ChapterTimelines"/>), started when the video is prepared; the
    /// timeline and the music follow the video's clock (<see cref="VideoSync"/>: re-synced on more than 0.1 s of drift,
    /// game time when the video ended or stalled). The file is read from StreamingAssets by URL (works inside the APK);
    /// if it is missing or fails to prepare within <c>prepareTimeout</c>, the skybox shows the stills and the timeline
    /// runs on game time. Pause (time scale 0, focus loss) pauses the video and the timeline. Raises <c>finished</c>
    /// once at the end. The rig is never moved. 0 allocations per frame.
    /// </summary>
    public sealed class Video360Player : MonoBehaviour
    {
        [SerializeField] private Video360Kind kind = Video360Kind.Intro;
        [SerializeField] private VideoPlayer video;
        [Tooltip("File name under StreamingAssets/Video (e.g. memory_360.mp4). Missing or failing = still images.")]
        [SerializeField] private string videoFile = "memory_360.mp4";
        [SerializeField] private RenderTexture target;
        [Tooltip("Skybox material asset; a runtime copy is used.")]
        [SerializeField] private Material skybox;
        [Tooltip("Still images per shot (placeholder until the video exists): shot 1, shot 2 …")]
        [SerializeField] private Texture[] stills = new Texture[0];
        [SerializeField] private VoidEventChannel finished;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private BoolEventChannel pauseChanged;
        [Tooltip("Intro: the cuts between shots fade through GameFlow's ScreenFader (1 = black, 0 = clear); the video has no fades of its own.")]
        [SerializeField] private FloatEventChannel cutFadeRequested;
        [Tooltip("Longest wait for the video to prepare before the stills are used, s.")]
        [SerializeField] private float prepareTimeout = 3f;

        [Header("Audio played by Unity")]
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource ambience;
        [Tooltip("3D voice source at the radio (intro) or the father figure (memory).")]
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioClip radioClick;
        [SerializeField] private AudioClip radioStatic;
        [SerializeField] private AudioClip[] lines = new AudioClip[0];
        [Tooltip("Subtitle text of each line (same order as lines).")]
        [SerializeField] private string[] lineTexts = new string[0];
        [SerializeField] private SubtitleEventChannel subtitleRequested;
        [SerializeField] private AudioClip woodCrack;
        [SerializeField] private AudioClip jumpThud;

        [SerializeField] private float fadeSeconds = 0.5f;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        private enum Mode { Preparing, Video, Stills }

        private CueTimeline timeline;
        private Material sky;
        private Mode mode = Mode.Preparing;
        private float prepareTimer;
        private readonly VideoSync sync = new VideoSync();
        private bool videoEnded;
        private VideoPlayer.EventHandler onEnded;
        private bool paused;
        private bool done;
        private int shot;
        private float exposureTarget = 1f;
        private float exposure;
        private VideoPlayer.EventHandler onPrepared;
        private VideoPlayer.ErrorEventHandler onError;
        private System.Action<bool> onPause;

        public float PlayTime => timeline == null ? 0f : timeline.Time;

        /// <summary>Length of this video's timeline, s (the memory: max(15, narration + 2), ChapterTimelines.MemoryLength).</summary>
        public float Length => timeline == null ? 0f : timeline.Length;
        public bool IsFinished => done;
        public bool UsingVideo => mode == Mode.Video;
        public bool UsingStills => mode == Mode.Stills;

        /// <summary>Index of the still shown (stills mode; 0 = the first shot).</summary>
        public int Shot => shot;

        /// <summary>Video time minus music time, s (0 without music or video).</summary>
        public float AudioDrift => mode == Mode.Video && music != null && music.isPlaying ? (float)video.time - music.time : 0f;

        private void Awake()
        {
            // The memory lasts as long as its narration needs (ChapterTimelines.MemoryLength): never cut the father off.
            timeline = kind == Video360Kind.Intro
                ? ChapterTimelines.Intro()
                : ChapterTimelines.Memory(lines.Length > 0 && lines[0] != null ? lines[0].length : 0f);
            timeline.Fired += OnCue;
            onPrepared = OnPrepared;
            onError = OnVideoError;
            onEnded = OnVideoEnded;
            onPause = OnPause;
            if (skybox != null)
            {
                sky = new Material(skybox) { name = skybox.name + " (runtime)" };
            }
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
            ApplySky();
            string url = System.IO.Path.Combine(Application.streamingAssetsPath, "Video", videoFile);
            // On Android StreamingAssets is inside the APK (jar: URL): only the VideoPlayer can tell; elsewhere a missing
            // file goes straight to the stills.
            bool tryVideo = video != null && !string.IsNullOrEmpty(videoFile) &&
                            (Application.platform == RuntimePlatform.Android || System.IO.File.Exists(url));
            if (!tryVideo)
            {
                UseStills();
                return;
            }
            video.source = VideoSource.Url;
            video.url = url;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = target;
            video.audioOutputMode = VideoAudioOutputMode.None;
            video.playOnAwake = false;
            video.prepareCompleted += onPrepared;
            video.errorReceived += onError;
            video.loopPointReached += onEnded;
            video.Prepare();
            SetExposure(0f);
        }

        /// <summary>
        /// Render settings belong to the active scene: the sky is set only while this scene is active (an overlay becomes
        /// active after its load), so the scene below keeps its own sky and gets it back when this one unloads.
        /// </summary>
        private void ApplySky()
        {
            if (sky != null && RenderSettings.skybox != sky && gameObject.scene == SceneManager.GetActiveScene())
            {
                RenderSettings.skybox = sky;
            }
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (mode != Mode.Preparing)
            {
                return;
            }
            mode = Mode.Video;
            if (sky != null)
            {
                sky.SetTexture(MainTexId, target);
            }
            // The intro's video has no fades (they are the ScreenFader's, cut cues); the memory's carries its own.
            exposureTarget = 1f;
            SetExposure(1f);
            if (!paused)
            {
                video.Play();
            }
            StartAudio();
        }

        private void OnVideoError(VideoPlayer source, string message)
        {
            if (mode == Mode.Preparing)
            {
                Debug.LogWarning($"Video360Player: {videoFile} failed ({message}); showing the stills.", this);
                UseStills();
            }
            else if (mode == Mode.Video)
            {
                // Failed while playing: the timeline finishes on game time, never a soft-lock (review 2026-12-14).
                Debug.LogWarning($"Video360Player: {videoFile} failed while playing ({message}); the timeline runs on game time.", this);
                videoEnded = true;
            }
        }

        private void OnVideoEnded(VideoPlayer source)
        {
            videoEnded = true;
        }

        private void PrepareTimedOut()
        {
            Debug.LogWarning($"Video360Player: {videoFile} not prepared in {prepareTimeout} s; showing the stills.", this);
            UseStills();
        }

        private void UseStills()
        {
            mode = Mode.Stills;
            if (video != null)
            {
                video.Stop();
                video.enabled = false;
            }
            if (sky != null)
            {
                sky.SetTexture(MainTexId, stills.Length > 0 ? stills[0] : null);
            }
            // The memory opens from black (its FadeIn cue at 0 s); the intro starts lit (its fades are the ScreenFader's).
            SetExposure(kind == Video360Kind.Memory ? 0f : 1f);
            exposureTarget = exposure;
            StartAudio();
        }

        private void StartAudio()
        {
            if (paused)
            {
                return;
            }
            if (music != null && !music.isPlaying)
            {
                music.Play();
            }
            if (ambience != null && !ambience.isPlaying)
            {
                ambience.Play();
            }
        }

        private void OnPause(bool value)
        {
            paused = value;
            if (!paused && mode != Mode.Preparing)
            {
                StartAudio();
            }
            if (mode != Mode.Video || video == null)
            {
                return;
            }
            if (paused)
            {
                video.Pause();
            }
            else if (VideoSync.PlayOnResume(videoEnded))
            {
                video.Play();
            }
        }

        private void Update()
        {
            if (done || paused)
            {
                return;
            }
            ApplySky();
            float dt = Time.deltaTime;
            switch (mode)
            {
                case Mode.Preparing:
                    prepareTimer += dt;
                    if (prepareTimer >= prepareTimeout)
                    {
                        PrepareTimedOut();
                    }
                    return;
                case Mode.Video:
                    FollowVideo(dt);
                    break;
                default:
                    timeline.Advance(dt);
                    break;
            }
            if (mode == Mode.Stills)
            {
                SetExposure(Mathf.MoveTowards(exposure, exposureTarget, dt / Mathf.Max(0.01f, fadeSeconds)));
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

        /// <summary>
        /// The timeline and the music follow the video (<see cref="VideoSync"/>): the timeline jumps forward when the
        /// video is ahead and waits when it lags; the music is moved to the video's time when it drifts more than 0.1 s.
        /// </summary>
        private void FollowVideo(float dt)
        {
            float vt = (float)video.time;
            bool musicOn = music != null && music.clip != null && music.isPlaying && vt < music.clip.length;
            VideoSyncStep step = sync.Step(vt, timeline.Time, musicOn ? music.time : vt, musicOn, dt, videoEnded);
            if (step.SeekMusic)
            {
                music.time = step.SeekTo;
            }
            if (step.SeekTimeline)
            {
                timeline.SeekTo(step.SeekTo);
                return;
            }
            timeline.Advance(step.Advance);
        }

        private void SetExposure(float value)
        {
            exposure = value;
            if (sky != null)
            {
                sky.SetFloat(ExposureId, value);
            }
        }

        private void OnCue(Cue cue)
        {
            switch (cue.Id)
            {
                case ChapterTimelines.FadeOut:
                    if (kind == Video360Kind.Intro)
                    {
                        CutFade(1f);
                    }
                    else
                    {
                        exposureTarget = 0f;
                    }
                    break;
                case ChapterTimelines.FadeIn:
                    if (kind == Video360Kind.Intro)
                    {
                        CutFade(0f);
                    }
                    else
                    {
                        exposureTarget = 1f;
                    }
                    break;
                case ChapterTimelines.ShotRoom:
                case ChapterTimelines.ShotCrack:
                    // Stills: the next shot, while the screen is black (the cut cue sits between a FadeOut and a FadeIn).
                    if (mode == Mode.Stills && shot + 1 < stills.Length)
                    {
                        shot++;
                        if (sky != null)
                        {
                            sky.SetTexture(MainTexId, stills[shot]);
                        }
                    }
                    break;
                case ChapterTimelines.RadioClick:
                    PlayOn(voice, radioClick);
                    break;
                case ChapterTimelines.RadioStatic:
                    PlayOn(voice, radioStatic);
                    break;
                case ChapterTimelines.IntroLine1:
                case ChapterTimelines.MemoryNarration:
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

        private void CutFade(float alpha)
        {
            if (cutFadeRequested != null)
            {
                cutFadeRequested.Raise(alpha);
            }
        }

        private void PlayLine(int index)
        {
            if (index < lines.Length)
            {
                PlayOn(voice, lines[index]);
                if (subtitleRequested != null && index < lineTexts.Length && lines[index] != null)
                {
                    subtitleRequested.Raise(new Subtitle(lineTexts[index], lines[index].length));
                }
            }
        }

        private static void PlayOn(AudioSource source, AudioClip clip)
        {
            if (source != null && clip != null)
            {
                source.PlayOneShot(clip);
            }
        }

        private void OnDestroy()
        {
            if (video != null)
            {
                video.prepareCompleted -= onPrepared;
                video.errorReceived -= onError;
                video.loopPointReached -= onEnded;
            }
            if (sky != null)
            {
                if (RenderSettings.skybox == sky && gameObject.scene == SceneManager.GetActiveScene())
                {
                    RenderSettings.skybox = null;
                }
                Destroy(sky);
            }
        }
    }
}
