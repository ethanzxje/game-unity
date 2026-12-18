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
        public void IntroCues_ThreePressesThenThreeLines_NoCuts()
        {
            var tl = ChapterTimelines.Intro();
            int[] expected = { ChapterTimelines.RadioClick, ChapterTimelines.RadioStatic,
                ChapterTimelines.IntroLine1, ChapterTimelines.IntroLine2, ChapterTimelines.IntroLine3 };
            Assert.AreEqual(expected.Length, tl.Count);
            for (int i = 0; i < tl.Count; i++)
            {
                Assert.AreEqual(expected[i], tl.CueAt(i).Id);
                if (i > 0) Assert.Greater(tl.CueAt(i).Time, tl.CueAt(i - 1).Time);
                Assert.AreEqual(i < 3 ? 1f : 0f, IntroHandsDirector.Press(tl.CueAt(i).Time), .0001f);
            }
            Assert.AreEqual(0f, IntroHandsDirector.Press(0f), .0001f);
            Assert.GreaterOrEqual(tl.Length - tl.TimeOf(ChapterTimelines.IntroLine3), 3.5f);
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
        public void Memory_PauseDoesNotReplayTheTuneOrAdvanceNarration()
        {
            var timeline = ChapterTimelines.Memory(21.7f);
            var cues = new List<int>();
            timeline.Fired += cue => cues.Add(cue.Id);
            timeline.Advance(0f);
            timeline.Advance(0f);
            CollectionAssert.AreEqual(new[] { ChapterTimelines.FadeIn }, cues);
            timeline.Advance(.5f);
            timeline.Advance(0f);
            timeline.Advance(timeline.Length);
            CollectionAssert.AreEqual(new[] { ChapterTimelines.FadeIn, ChapterTimelines.MemoryNarration,
                ChapterTimelines.FadeOut }, cues);
            Assert.IsTrue(timeline.Finished);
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
            Assert.AreEqual(26f, tl.Length, 1e-4f);
            float horn1 = tl.TimeOf(ChapterTimelines.Horn1);
            float horn2 = tl.TimeOf(ChapterTimelines.Horn2);
            Assert.AreEqual(tl.TimeOf(ChapterTimelines.ShipTurns), horn1, .0001f);
            Assert.GreaterOrEqual(tl.Length - tl.TimeOf(ChapterTimelines.Title), 6f);
            Assert.Greater(ShipTurn.MusicLevel(ChapterTimelines.TitleAt), ShipTurn.MusicLevel(4.4f));
            Assert.Less(horn1, horn2);
            Assert.Less(horn2, tl.TimeOf(ChapterTimelines.EndingLine));
            Assert.Less(tl.TimeOf(ChapterTimelines.EndingLine), tl.TimeOf(ChapterTimelines.LastLine));
            Assert.Less(tl.TimeOf(ChapterTimelines.LastLine), tl.TimeOf(ChapterTimelines.RadioFade));
            Assert.Less(tl.TimeOf(ChapterTimelines.RadioFade), tl.TimeOf(ChapterTimelines.Title));
            Assert.LessOrEqual(tl.TimeOf(ChapterTimelines.Title), 30f);
        }

        [Test]
        public void Turn_WaitsForViewThenBeam_OrBeamTimeout()
        {
            var target = UnityEngine.Vector3.forward * 100f;
            Assert.IsTrue(ShipTurn.Hit(UnityEngine.Vector3.forward, target));
            Assert.IsFalse(ShipTurn.Hit(UnityEngine.Vector3.back, target));
            Assert.IsFalse(ShipTurn.Hit(UnityEngine.Vector3.forward, target + UnityEngine.Vector3.right * 15f));
            Assert.IsFalse(ShipTurn.Ready(false, true, 10f));
            Assert.IsFalse(ShipTurn.Ready(true, false, 3f));
            Assert.IsTrue(ShipTurn.Ready(true, true, 3f));
            Assert.IsTrue(ShipTurn.Ready(true, false, 7f));
        }

        [Test]
        public void ShipTurn_YawEasesFromStartToEnd()
        {
            Assert.AreEqual(0f, ShipTurn.Yaw(0f, 60f, -2f, 8f), 1e-4f);
            Assert.AreEqual(30f, ShipTurn.Yaw(0f, 60f, 4f, 8f), 1e-3f);
            Assert.AreEqual(60f, ShipTurn.Yaw(0f, 60f, 9f, 8f), 1e-4f);
        }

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
