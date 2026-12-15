using NUnit.Framework;

namespace MyVrGame.Story.Tests
{
    /// <summary>15-video-360.md "Playback in the game": the audio is re-synced to the video when it drifts more than 0.1 s.</summary>
    public sealed class VideoSyncTests
    {
        [Test]
        public void PlayOnResume_AfterTheVideoEnded_DoesNotRestartIt()
        {
            // Review 2026-12-14: an unpause after the end must not replay the memory from frame 0.
            Assert.IsFalse(VideoSync.PlayOnResume(true));
            Assert.IsTrue(VideoSync.PlayOnResume(false));
        }

        [Test]
        public void Step_InSync_AdvancesNoSeek()
        {
            var sync = new VideoSync();
            VideoSyncStep s = sync.Step(10f, 10f, 10.05f, true, 0.02f);
            Assert.AreEqual(0.02f, s.Advance, 1e-6f);
            Assert.IsFalse(s.SeekTimeline);
            Assert.IsFalse(s.SeekMusic);
        }

        [Test]
        public void Step_MusicDriftsMoreThanTolerance_MusicMovedToVideoTime()
        {
            var sync = new VideoSync();
            VideoSyncStep s = sync.Step(10f, 10f, 10.15f, true, 0.02f);
            Assert.IsTrue(s.SeekMusic);
            Assert.AreEqual(10f, s.SeekTo, 1e-6f);
            s = sync.Step(10f, 10f, 9.85f, true, 0.02f);
            Assert.IsFalse(s.SeekMusic, "cooldown: not every frame");
            bool seeked = false;
            for (int i = 0; i < 60; i++)
            {
                seeked |= sync.Step(10f, 10f, 9.85f, true, 0.02f).SeekMusic;
            }
            Assert.IsTrue(seeked, "music behind the picture is re-synced too, after the cooldown");
        }

        [Test]
        public void Step_MusicNotPlaying_NoMusicSeek()
        {
            var sync = new VideoSync();
            Assert.IsFalse(sync.Step(10f, 10f, 0f, false, 0.02f).SeekMusic);
        }

        [Test]
        public void Step_VideoAhead_TimelineJumpsToVideo()
        {
            var sync = new VideoSync();
            VideoSyncStep s = sync.Step(5.3f, 5f, 5.3f, true, 0.02f);
            Assert.IsTrue(s.SeekTimeline);
            Assert.AreEqual(5.3f, s.SeekTo, 1e-6f);
        }

        [Test]
        public void Step_VideoLags_TimelineHolds()
        {
            var sync = new VideoSync();
            VideoSyncStep s = sync.Step(4.7f, 5f, 4.7f, true, 0.02f);
            Assert.AreEqual(0f, s.Advance, 1e-6f);
            Assert.IsFalse(s.SeekTimeline);
        }

        [Test]
        public void Step_SmallLead_AdvancesNormally()
        {
            var sync = new VideoSync();
            VideoSyncStep s = sync.Step(5.05f, 5f, 5.05f, true, 0.02f);
            Assert.IsFalse(s.SeekTimeline);
            Assert.AreEqual(0.02f, s.Advance, 1e-6f);
        }

        [Test]
        public void Step_VideoEndedBeforeTimeline_TimelineRunsOnGameTime()
        {
            var sync = new VideoSync();
            // The encode is shorter than the timeline: the video sits at its end, the timeline must still finish.
            VideoSyncStep s = sync.Step(34f, 34.5f, 0f, false, 0.02f, videoEnded: true);
            Assert.AreEqual(0.02f, s.Advance, 1e-6f);
            Assert.IsFalse(s.SeekTimeline);
            Assert.IsTrue(sync.OnGameTime);
        }

        [Test]
        public void Step_VideoClockStalled_AfterStallSeconds_GameTime()
        {
            var sync = new VideoSync();
            VideoSyncStep s = default;
            for (int i = 0; i < 90; i++)
            {
                s = sync.Step(10f, 10.5f, 0f, false, 0.02f);
            }
            Assert.AreEqual(0f, s.Advance, 1e-6f, "1.8 s of stall: still holding");
            for (int i = 0; i < 20; i++)
            {
                s = sync.Step(10f, 10.5f, 0f, false, 0.02f);
            }
            Assert.IsTrue(sync.OnGameTime, "stalled for 2 s");
            Assert.AreEqual(0.02f, s.Advance, 1e-6f);
        }

        [Test]
        public void Step_StallThenClockMovesAgain_BackOnTheVideoClock()
        {
            var sync = new VideoSync();
            for (int i = 0; i < 110; i++)
            {
                sync.Step(10f, 10f, 0f, false, 0.02f);
            }
            Assert.IsTrue(sync.OnGameTime, "stalled 2.2 s");
            sync.Step(10.03f, 12.2f, 0f, false, 0.02f);
            Assert.IsFalse(sync.OnGameTime, "the clock moves again: back on the video clock");
        }

        [Test]
        public void Step_AfterEnd_StaysOnGameTime()
        {
            var sync = new VideoSync();
            sync.Step(34f, 34f, 0f, false, 0.02f, videoEnded: true);
            sync.Step(34.1f, 34.02f, 0f, false, 0.02f);
            Assert.IsTrue(sync.OnGameTime);
        }
    }
}
