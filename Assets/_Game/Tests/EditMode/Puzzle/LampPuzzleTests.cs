using System.Collections.Generic;
using MyVrGame.Puzzle;
using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Lamp puzzle of lighthouse 1 (02-gameplay.md §5): steps 0–7, both chains in either order.</summary>
    public sealed class LampPuzzleTests
    {
        [Test]
        public void InLampRoom_PuzzleThroughTitle_NotStartScreenOrBefore()
        {
            // Review 2026-12-14: StartScreen is appended after Title in the enum but is not the lamp room.
            Assert.IsTrue(LampPuzzle.InLampRoom(MyVrGame.Core.Flow.ChapterState.Puzzle));
            Assert.IsTrue(LampPuzzle.InLampRoom(MyVrGame.Core.Flow.ChapterState.Title));
            Assert.IsFalse(LampPuzzle.InLampRoom(MyVrGame.Core.Flow.ChapterState.StartScreen));
            Assert.IsFalse(LampPuzzle.InLampRoom(MyVrGame.Core.Flow.ChapterState.Docking));
        }

        private LampPuzzle puzzle;
        private readonly List<PuzzleLine> lines = new List<PuzzleLine>();
        private readonly List<int> steps = new List<int>();
        private int litCount;

        [SetUp]
        public void SetUp()
        {
            puzzle = new LampPuzzle(PuzzleRules.Default);
            lines.Clear();
            steps.Clear();
            litCount = 0;
            puzzle.LineRequested += l => lines.Add(l);
            puzzle.HintStepChanged += s => steps.Add(s);
            puzzle.Lit += () => litCount++;
        }

        private void LightWick()
        {
            puzzle.MirrorUpdate(true, 2.01f);
        }

        private void LockRings()
        {
            puzzle.RingLocked(0);
            puzzle.RingLocked(1);
            puzzle.RingLocked(2);
        }

        [Test]
        public void Enter_LooksAtTable_RequestsWickOutLineOnce()
        {
            puzzle.Arrive();
            lines.Clear();
            puzzle.Enter();
            puzzle.Enter();
            CollectionAssert.AreEqual(new[] { PuzzleLine.WickOutFrameEmpty }, lines);
            Assert.AreEqual(1, puzzle.HintStep);
        }

        [Test]
        public void Arrive_AfterLampRoomFade_RoomLineOnceThenWickOut()
        {
            // 16-scene-script.md scene 4: "after the fade, into the lamp room" line, before scene 5's opening line.
            puzzle.Arrive();
            puzzle.Arrive();
            puzzle.Enter();
            CollectionAssert.AreEqual(new[] { PuzzleLine.RoomUnchanged, PuzzleLine.WickOutFrameEmpty }, lines);
        }

        [Test]
        public void Enter_BeforeArrive_RoomLineStillFirst()
        {
            // The table can come into view during the fade-in: the scene-4 line must still play first.
            puzzle.Enter();
            puzzle.Arrive();
            CollectionAssert.AreEqual(new[] { PuzzleLine.RoomUnchanged, PuzzleLine.WickOutFrameEmpty }, lines);
        }

        [Test]
        public void TakeMatch_TrayClosed_Refused()
        {
            // §5 step 1: no match can be taken until the tray is fully open.
            Assert.IsFalse(puzzle.TakeMatch());
            puzzle.OpenTray();
            Assert.IsTrue(puzzle.TakeMatch());
            Assert.IsTrue(puzzle.HasMatch);
        }

        [Test]
        public void Strike_WithoutMatch_DoesNothing()
        {
            Assert.IsFalse(puzzle.Strike());
            Assert.AreEqual(0, puzzle.Strikes);
        }

        [Test]
        public void Strike_TwoStrikes_SunLineOnceAndNeverFlame()
        {
            // §5 step 2: no flame however many strikes; after 2 strikes the father mentions the sun.
            puzzle.OpenTray();
            puzzle.TakeMatch();
            Assert.IsTrue(puzzle.Strike());
            CollectionAssert.DoesNotContain(lines, PuzzleLine.MatchesDamp);
            puzzle.Strike();
            puzzle.Strike();
            puzzle.Strike();
            Assert.AreEqual(1, lines.FindAll(l => l == PuzzleLine.MatchesDamp).Count);
            Assert.IsFalse(puzzle.WickLit);
            Assert.AreEqual(4, puzzle.Strikes);
        }

        [Test]
        public void MirrorUpdate_TwoSecondsOnWick_LightsWickWithPraise()
        {
            puzzle.MirrorUpdate(true, 1.0f);
            Assert.IsFalse(puzzle.WickLit);
            puzzle.MirrorUpdate(true, 1.0f);
            Assert.IsTrue(puzzle.WickLit);
            Assert.Contains(PuzzleLine.WickPraise, lines);
        }

        [Test]
        public void MirrorUpdate_SpotLeavesWick_DwellRestarts()
        {
            puzzle.MirrorUpdate(true, 1.5f);
            puzzle.MirrorUpdate(false, 0.1f);
            puzzle.MirrorUpdate(true, 1.5f);
            Assert.IsFalse(puzzle.WickLit);
        }

        [Test]
        public void MirrorUpdate_SpotTouchesWick_RaisesTouchOnce()
        {
            int touches = 0;
            puzzle.SpotTouchedWick += () => touches++;
            puzzle.MirrorUpdate(true, 0.1f);
            puzzle.MirrorUpdate(true, 0.1f);
            puzzle.MirrorUpdate(false, 0.1f);
            puzzle.MirrorUpdate(true, 0.1f);
            Assert.AreEqual(2, touches);
        }

        [Test]
        public void RingLocked_PraisesRingsOneAndTwo_ThenFaceTheSeaWhenWickLit()
        {
            LightWick();
            lines.Clear();
            LockRings();
            CollectionAssert.AreEqual(new[] { PuzzleLine.RingPraise, PuzzleLine.RingPraise, PuzzleLine.FaceTheSea }, lines);
            Assert.AreEqual(7, puzzle.HintStep);
        }

        [Test]
        public void RingLocked_AllRingsWithoutFlame_SaysLensReadyNoFire()
        {
            // §5 order mix-ups: all 3 rings in but no flame.
            LockRings();
            Assert.AreEqual(PuzzleLine.LensReadyNoFire, lines[lines.Count - 1]);
            Assert.AreEqual(1, puzzle.HintStep, "then hints for the fire chain");
        }

        [Test]
        public void RingLocked_SameRingTwice_CountsOnce()
        {
            puzzle.RingLocked(0);
            puzzle.RingLocked(0);
            Assert.AreEqual(1, puzzle.RingsLocked);
        }

        [Test]
        public void Rings_OutsideInOnly_UndoInnermostUntilLit()
        {
            puzzle.RingLocked(1);
            puzzle.RingLocked(2);
            Assert.AreEqual(0, puzzle.RingsLocked);
            CollectionAssert.AreEqual(new[] { PuzzleLine.RingOrder }, lines);
            LockRings();
            Assert.IsFalse(puzzle.TryRemove(0, 0.2f));
            Assert.IsFalse(puzzle.TryRemove(2, -0.1f));
            Assert.IsFalse(puzzle.TryRemove(2, 0.059f));
            for (int i = 2; i >= 0; i--)
            {
                Assert.IsTrue(puzzle.TryRemove(i, 0.06f));
                Assert.AreEqual(i, puzzle.RingsLocked);
                Assert.AreEqual(4 + i, puzzle.HintStep);
            }
            LightWick();
            LockRings();
            puzzle.LensUpdate(0f);
            Assert.IsTrue(puzzle.IsLit);
            Assert.IsFalse(puzzle.TryRemove(2, 0.1f));
        }

        [Test]
        public void LensUpdate_AimedAtSeaWithFireButNoRings_SaysFireNoLensOnce()
        {
            // §5 order mix-ups: flame lit but rings missing.
            LightWick();
            lines.Clear();
            puzzle.LensUpdate(5f);
            puzzle.LensUpdate(4f);
            CollectionAssert.AreEqual(new[] { PuzzleLine.FireNoLens }, lines);
            Assert.AreEqual(0, litCount);
            Assert.AreEqual(4, puzzle.HintStep);
        }

        [Test]
        public void LensUpdate_AllDoneWithinTenDegrees_LightIsLitOnce()
        {
            LightWick();
            LockRings();
            puzzle.LensUpdate(10.5f);
            Assert.AreEqual(0, litCount, "10.5° is outside the 10° threshold");
            puzzle.LensUpdate(9.5f);
            puzzle.LensUpdate(0f);
            Assert.AreEqual(1, litCount);
            Assert.IsTrue(puzzle.IsLit);
            Assert.AreEqual(8, puzzle.HintStep);
        }

        [Test]
        public void Lit_RingsFirstThenFire_AlsoWorks()
        {
            // Steps 4–6 before 1–3 (either order), the lens already facing the sea.
            LockRings();
            puzzle.LensUpdate(2f);
            Assert.AreEqual(0, litCount);
            LightWick();
            Assert.AreEqual(1, litCount);
        }

        [Test]
        public void Lit_FatherStaysSilentOnStepSeven()
        {
            LightWick();
            LockRings();
            lines.Clear();
            puzzle.LensUpdate(0f);
            Assert.AreEqual(0, lines.Count);
        }

        [Test]
        public void HintStep_FollowsTheFireChain()
        {
            puzzle.Enter();
            Assert.AreEqual(1, puzzle.HintStep);
            puzzle.OpenTray();
            puzzle.TakeMatch();
            Assert.AreEqual(2, puzzle.HintStep);
            puzzle.Strike();
            puzzle.Strike();
            Assert.AreEqual(3, puzzle.HintStep);
            LightWick();
            Assert.AreEqual(4, puzzle.HintStep);
            puzzle.RingLocked(0);
            Assert.AreEqual(5, puzzle.HintStep);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, steps);
        }

        [Test]
        public void CutPlan_OneRing_LensNeedsOnlyOne()
        {
            var rules = PuzzleRules.Default;
            rules.RingCount = 1;
            var p = new LampPuzzle(rules);
            int lit = 0;
            p.Lit += () => lit++;
            p.MirrorUpdate(true, 2.1f);
            p.RingLocked(0);
            p.LensUpdate(0f);
            Assert.AreEqual(1, lit);
        }

        [Test]
        public void CutPlan_NoLensStep_LitWhenBothChainsDone()
        {
            var rules = PuzzleRules.Default;
            rules.LensTurnRequired = false;
            var p = new LampPuzzle(rules);
            int lit = 0;
            p.Lit += () => lit++;
            p.MirrorUpdate(true, 2.1f);
            p.RingLocked(0);
            p.RingLocked(1);
            p.RingLocked(2);
            Assert.AreEqual(1, lit);
        }

        /// <summary>§5 order mix-up lines are said once: rings done before the fire, then the lens turned to the sea.</summary>
        [Test]
        public void LensUpdate_RingsDoneBeforeFireThenLensAimed_LensReadyNoFireSaidOnce()
        {
            var puzzle = new LampPuzzle(PuzzleRules.Default);
            int said = 0;
            puzzle.LineRequested += line => { if (line == PuzzleLine.LensReadyNoFire) said++; };
            puzzle.Enter();
            puzzle.RingLocked(0);
            puzzle.RingLocked(1);
            puzzle.RingLocked(2);
            puzzle.LensUpdate(0f);
            Assert.AreEqual(1, said);
        }
    }
}
