using System.Collections.Generic;
using MyVrGame.Story;
using NUnit.Framework;

namespace MyVrGame.Story.Tests
{
    /// <summary>Cue timelines of the 360° videos (15-video-360.md) and the ending (03-content.md §5).</summary>
    public sealed class TimelineTests
    {
        [Test]
        public void Advance_FiresEachCueOnceInOrder()
        {
            var tl = new CueTimeline(new[] { new Cue(1f, 1), new Cue(2f, 2), new Cue(2f, 3) }, 5f);
            var fired = new List<int>();
            tl.Fired += c => fired.Add(c.Id);
            tl.Advance(1.5f);
            tl.Advance(1.5f);
            tl.Advance(1.0f);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, fired);
            Assert.IsFalse(tl.Finished);
            tl.Advance(1.1f);
            Assert.IsTrue(tl.Finished);
        }

        [Test]
        public void SeekTo_VideoTimeDrifted_SkipsWithoutRefiring()
        {
            // 15-video-360.md: audio is re-aligned to the video when they drift > 0.1 s.
            var tl = new CueTimeline(new[] { new Cue(1f, 1), new Cue(3f, 2) }, 5f);
            int count = 0;
            tl.Fired += c => count++;
            tl.Advance(0.5f);
            Assert.IsTrue(CueTimeline.NeedsResync(0.5f, 0.65f, 0.1f));
            Assert.IsFalse(CueTimeline.NeedsResync(0.5f, 0.58f, 0.1f));
            tl.SeekTo(3.5f);
            Assert.AreEqual(2, count, "cues passed by the seek still fire once");
            tl.SeekTo(3.6f);
            Assert.AreEqual(2, count);
        }

        [Test]
        public void IntroCues_MatchTheShotTable()
        {
            CueTimeline tl = ChapterTimelines.Intro();
            Assert.AreEqual(48f, tl.Length, 1e-4f);
            Assert.AreEqual(13f, tl.TimeOf(ChapterTimelines.RadioClick), 1e-4f);
            Assert.AreEqual(15f, tl.TimeOf(ChapterTimelines.IntroLine1), 1e-4f);
            Assert.AreEqual(20f, tl.TimeOf(ChapterTimelines.IntroLine2), 1e-4f);
            Assert.AreEqual(31f, tl.TimeOf(ChapterTimelines.IntroLine3), 1e-4f);
            Assert.AreEqual(45f, tl.TimeOf(ChapterTimelines.JumpPulse), 1e-4f);
        }

        [Test]
        public void MemoryCues_TwentyFiveSecondsNarrationAtOne()
        {
            CueTimeline tl = ChapterTimelines.Memory();
            Assert.AreEqual(25f, tl.Length, 1e-4f);
            Assert.AreEqual(1f, tl.TimeOf(ChapterTimelines.MemoryNarration), 1e-4f);
        }

        [Test]
        public void EndingCues_TwoHornsBeforeLastLine_TitleWithinThirtySeconds()
        {
            CueTimeline tl = ChapterTimelines.Ending();
            Assert.AreEqual(30f, tl.Length, 1e-4f);
            float horn1 = tl.TimeOf(ChapterTimelines.Horn1);
            float horn2 = tl.TimeOf(ChapterTimelines.Horn2);
            Assert.Less(tl.TimeOf(ChapterTimelines.ShipTurns), horn1);
            Assert.Less(horn1, horn2);
            Assert.Less(horn2, tl.TimeOf(ChapterTimelines.EndingLine));
            Assert.Less(tl.TimeOf(ChapterTimelines.EndingLine), tl.TimeOf(ChapterTimelines.LastLine));
            Assert.Less(tl.TimeOf(ChapterTimelines.LastLine), tl.TimeOf(ChapterTimelines.RadioFade));
            Assert.Less(tl.TimeOf(ChapterTimelines.RadioFade), tl.TimeOf(ChapterTimelines.Title));
            Assert.LessOrEqual(tl.TimeOf(ChapterTimelines.Title), 30f);
        }

        [Test]
        public void ShipTurn_YawEasesFromStartToEnd()
        {
            Assert.AreEqual(0f, ShipTurn.Yaw(0f, 60f, -2f, 8f), 1e-4f);
            Assert.AreEqual(30f, ShipTurn.Yaw(0f, 60f, 4f, 8f), 1e-3f);
            Assert.AreEqual(60f, ShipTurn.Yaw(0f, 60f, 9f, 8f), 1e-4f);
        }

        // 15-video-360.md intro: the radio click and the static start at 0:13 — same-time cues fire in listed order.
        [Test]
        public void Advance_TwoCuesSameTime_FireInListedOrder()
        {
            var timeline = new CueTimeline(new[] { new Cue(2f, 7), new Cue(1f, 5), new Cue(1f, 6) }, 3f);
            var fired = new System.Collections.Generic.List<int>();
            timeline.Fired += c => fired.Add(c.Id);
            timeline.Advance(3f);
            CollectionAssert.AreEqual(new[] { 5, 6, 7 }, fired);
        }
    }
}
