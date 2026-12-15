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
            Assert.AreEqual(35f, tl.Length, 1e-4f);
            Assert.That(tl.Length, Is.InRange(33f, 37f), "16-scene-script scene 1: 33–37 s (shortened 2026-12-12)");
            Assert.AreEqual(6f, tl.TimeOf(ChapterTimelines.RadioClick), 1e-4f);
            Assert.AreEqual(7.5f, tl.TimeOf(ChapterTimelines.IntroLine1), 1e-4f);
            Assert.AreEqual(12f, tl.TimeOf(ChapterTimelines.IntroLine2), 1e-4f);
            Assert.AreEqual(22.5f, tl.TimeOf(ChapterTimelines.IntroLine3), 1e-4f);
            Assert.AreEqual(33.5f, tl.TimeOf(ChapterTimelines.JumpPulse), 1e-4f);
        }

        [Test]
        public void IntroCues_RadioSpeaksInTheRoomShot_LinesDoNotOverlap()
        {
            CueTimeline tl = ChapterTimelines.Intro();
            float room = tl.TimeOf(ChapterTimelines.ShotRoom);
            Assert.Less(room + 1f, tl.TimeOf(ChapterTimelines.RadioClick), "the room is on screen before the click");
            // Placeholder line lengths 4 / 10 / 6 s (05-audio.md): each line ends before the next cue that uses the radio.
            Assert.LessOrEqual(tl.TimeOf(ChapterTimelines.IntroLine1) + 4f, tl.TimeOf(ChapterTimelines.IntroLine2));
            Assert.LessOrEqual(tl.TimeOf(ChapterTimelines.IntroLine2) + 10f, tl.TimeOf(ChapterTimelines.IntroLine3));
            Assert.LessOrEqual(tl.TimeOf(ChapterTimelines.IntroLine3) + 6f, tl.TimeOf(ChapterTimelines.ShotCrack) - 0.65f,
                "all 3 lines end before the fade to the crack shot");
            Assert.Less(tl.TimeOf(ChapterTimelines.ShotCrack), tl.TimeOf(ChapterTimelines.WoodCrack));
            // 4 crack stages, 0.6 s apart from the crack cue: the last one shows before the jump fade.
            Assert.Less(tl.TimeOf(ChapterTimelines.WoodCrack) + 3 * 0.6f, ChapterTimelines.IntroJumpFadeAt);
        }

        [Test]
        public void IntroCues_EveryViewpointCutHappensWhileBlack()
        {
            Assert.IsTrue(CutSceneMath.CutsHappenInBlack(ChapterTimelines.Intro(),
                ChapterTimelines.CutFadeSeconds + ChapterTimelines.CutMarginSeconds));
        }

        [Test]
        public void CutsHappenInBlack_FalseForACutInView()
        {
            var tl = new CueTimeline(new[] { new Cue(1f, ChapterTimelines.ShotRoom), new Cue(2f, ChapterTimelines.FadeIn) }, 5f);
            Assert.IsFalse(CutSceneMath.CutsHappenInBlack(tl, 0.4f));
        }

        [Test]
        public void CutsHappenInBlack_FalseWhenTheFadeHasNotFinished()
        {
            var tl = new CueTimeline(new[]
            {
                new Cue(1f, ChapterTimelines.FadeOut), new Cue(1.2f, ChapterTimelines.ShotRoom), new Cue(2f, ChapterTimelines.FadeIn),
            }, 5f);
            Assert.IsFalse(CutSceneMath.CutsHappenInBlack(tl, 0.4f));
        }

        [Test]
        public void CutsHappenInBlack_CutExactlyAtTheFadeEnd_TrueDespiteFloatRounding()
        {
            // 10.65f - 10f = 0.6499996f < 0.65f: the cut sits exactly where the fade (0.4 s) + margin (0.25 s) ends.
            var tl = new CueTimeline(new[]
            {
                new Cue(10f, ChapterTimelines.FadeOut), new Cue(10.65f, ChapterTimelines.ShotRoom), new Cue(10.75f, ChapterTimelines.FadeIn),
            }, 20f);
            Assert.IsTrue(CutSceneMath.CutsHappenInBlack(tl, 0.65f));
        }

        [Test]
        public void CutsHappenInBlack_Cut10msBeforeTheFadeEnd_False()
        {
            var tl = new CueTimeline(new[]
            {
                new Cue(10f, ChapterTimelines.FadeOut), new Cue(10.64f, ChapterTimelines.ShotRoom), new Cue(10.75f, ChapterTimelines.FadeIn),
            }, 20f);
            Assert.IsFalse(CutSceneMath.CutsHappenInBlack(tl, 0.65f));
        }

        [Test]
        public void CutsHappenInBlack_FalseWhenNoFadeInFollowsTheCut()
        {
            var tl = new CueTimeline(new[] { new Cue(1f, ChapterTimelines.FadeOut), new Cue(1.5f, ChapterTimelines.ShotCrack) }, 5f);
            Assert.IsFalse(CutSceneMath.CutsHappenInBlack(tl, 0.4f));
        }

        [Test]
        public void Ease_ClampedSmoothAndMonotonic()
        {
            Assert.AreEqual(0f, CutSceneMath.Ease(-1f, 1.2f), 1e-6f);
            Assert.AreEqual(0.5f, CutSceneMath.Ease(0.6f, 1.2f), 1e-6f);
            Assert.AreEqual(1f, CutSceneMath.Ease(5f, 1.2f), 1e-6f);
            Assert.AreEqual(1f, CutSceneMath.Ease(0f, 0f), 1e-6f);
            float last = 0f;
            for (float t = 0f; t <= 1.2f; t += 0.05f)
            {
                float v = CutSceneMath.Ease(t, 1.2f);
                Assert.GreaterOrEqual(v, last);
                last = v;
            }
        }

        [Test]
        public void MemoryCues_FifteenSecondsNarrationAfterTheFadeIn()
        {
            CueTimeline tl = ChapterTimelines.Memory();
            Assert.AreEqual(15f, tl.Length, 1e-4f);
            Assert.AreEqual(0.5f, tl.TimeOf(ChapterTimelines.MemoryNarration), 1e-4f);
            Assert.Less(tl.TimeOf(ChapterTimelines.FadeOut), tl.Length);
        }

        [Test]
        public void Memory_LongNarrationClip_TimelineCoversClipAndFade()
        {
            // 16-scene-script.md scene 8: the narration is never cut off (VO_Memory_01 is 26.5 s, decision log 2026-12-14).
            const float clip = 26.5f;
            CueTimeline tl = ChapterTimelines.Memory(clip);
            float narration = tl.TimeOf(ChapterTimelines.MemoryNarration);
            float fadeOut = tl.TimeOf(ChapterTimelines.FadeOut);
            Assert.GreaterOrEqual(fadeOut, narration + clip, "the fade out starts before the narration ends");
            Assert.GreaterOrEqual(tl.Length, narration + clip + ChapterTimelines.MemoryFadeOutSeconds);
        }

        [Test]
        public void Memory_ShortNarrationClip_KeepsFifteenSeconds()
        {
            Assert.AreEqual(15f, ChapterTimelines.Memory(8f).Length, 1e-4f);
            Assert.AreEqual(15f, ChapterTimelines.MemoryLength(-1f), 1e-4f);
        }

        [Test]
        public void Credits_AtMostFifteenSeconds_TeamThenSound()
        {
            CueTimeline tl = ChapterTimelines.Credits();
            Assert.LessOrEqual(tl.Length, 15f);
            Assert.Greater(tl.Length, 0f);
            Assert.Less(tl.TimeOf(ChapterTimelines.CreditsTeam), tl.TimeOf(ChapterTimelines.CreditsSound));
            Assert.Less(tl.TimeOf(ChapterTimelines.CreditsSound), tl.Length);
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

        // Intro: the radio click and the static start at the same time — same-time cues fire in listed order.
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
