namespace MyVrGame.Story
{
    /// <summary>What <see cref="VideoSync.Step"/> tells the player to do this frame.</summary>
    public struct VideoSyncStep
    {
        /// <summary>Seconds to advance the cue timeline (0 = hold while the picture lags).</summary>
        public float Advance;
        /// <summary>Jump the cue timeline to <see cref="SeekTo"/> (the video ran ahead).</summary>
        public bool SeekTimeline;
        /// <summary>Move the music to <see cref="SeekTo"/> (it drifted from the picture).</summary>
        public bool SeekMusic;
        public float SeekTo;
    }

    /// <summary>
    /// Keeps the Unity-played audio and the cue timeline on the 360° video's clock (15-video-360.md "Playback in the
    /// game": audio re-synced when it drifts more than 0.1 s). Plain C#: the picture is the master. The timeline waits
    /// while the picture lags (decode hitch) and jumps forward when the picture is ahead; the music is moved to the
    /// picture's time when they differ by more than <see cref="Tolerance"/>, at most once per <see cref="Cooldown"/>.
    /// </summary>
    public sealed class VideoSync
    {
        /// <summary>
        /// Whether a resume (unpause) restarts the video: never once it has ended, or the clip would replay from frame 0
        /// while the timeline already runs on game time (review 2026-12-14).
        /// </summary>
        public static bool PlayOnResume(bool videoEnded) => !videoEnded;

        public const float Tolerance = 0.1f;
        public const float Cooldown = 1f;
        /// <summary>The video's clock has not moved for this long while playing: stalled, the timeline runs on game time.</summary>
        public const float StallSeconds = 2f;

        private float timelineCooldown;
        private float musicCooldown;
        private float lastVideoTime = -1f;
        private float stalledFor;
        private bool ended;

        /// <summary>True once the video ended or stalled: the timeline runs on game time from then on (no soft-lock).</summary>
        public bool OnGameTime { get; private set; }

        /// <param name="videoEnded">The video reached its end (or failed) — e.g. an encode shorter than the timeline.</param>
        public VideoSyncStep Step(float videoTime, float timelineTime, float musicTime, bool musicPlaying, float deltaTime,
            bool videoEnded = false)
        {
            var step = new VideoSyncStep { SeekTo = videoTime };
            stalledFor = videoTime == lastVideoTime ? stalledFor + deltaTime : 0f;
            lastVideoTime = videoTime;
            if (videoEnded)
            {
                ended = true;
            }
            // A stall puts the timeline on game time only while it lasts (review 2026-12-14: a slow decoder start must
            // not drop sync for the whole video); the end of the video is final.
            OnGameTime = ended || stalledFor >= StallSeconds;
            if (OnGameTime)
            {
                // Review 2026-12-14: a video shorter than the timeline (or stalled) held the timeline forever.
                step.Advance = deltaTime;
                return step;
            }
            timelineCooldown -= deltaTime;
            musicCooldown -= deltaTime;
            float lead = videoTime - timelineTime;
            if (lead < -Tolerance)
            {
                step.Advance = 0f;
            }
            else if (lead > Tolerance && timelineCooldown <= 0f)
            {
                step.SeekTimeline = true;
                timelineCooldown = Cooldown;
            }
            else
            {
                step.Advance = deltaTime;
            }
            float drift = musicTime - videoTime;
            if (musicPlaying && (drift > Tolerance || drift < -Tolerance) && musicCooldown <= 0f)
            {
                step.SeekMusic = true;
                musicCooldown = Cooldown;
            }
            return step;
        }
    }
}
