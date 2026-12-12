using System.Collections.Generic;
using MyVrGame.Puzzle;
using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Lamp puzzle of lighthouse 1 (02-gameplay.md §5): steps 0–7, both chains in either order.</summary>
    public sealed class LampPuzzleTests
    {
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
            puzzle.Enter();
            puzzle.Enter();
            CollectionAssert.AreEqual(new[] { PuzzleLine.WickOutFrameEmpty }, lines);
            Assert.AreEqual(1, puzzle.HintStep);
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
            puzzle.RingLocked(1);
            puzzle.RingLocked(1);
            Assert.AreEqual(1, puzzle.RingsLocked);
        }

        [Test]
        public void RingUnlocked_LockedRing_CountDropsAndHintGoesBack()
        {
            // §5: a seated panel can be pulled out again until the light is lit.
            LightWick();
            LockRings();
            Assert.AreEqual(7, puzzle.HintStep);
            Assert.IsTrue(puzzle.RingUnlocked(1));
            Assert.AreEqual(2, puzzle.RingsLocked);
            Assert.IsFalse(puzzle.RingsDone);
            Assert.AreEqual(6, puzzle.HintStep, "back to the step of the missing panel");
        }

        [Test]
        public void RingUnlocked_NotLockedOrOutOfRange_Refused()
        {
            Assert.IsFalse(puzzle.RingUnlocked(0));
            Assert.IsFalse(puzzle.RingUnlocked(-1));
            Assert.IsFalse(puzzle.RingUnlocked(3));
            puzzle.RingLocked(0);
            Assert.IsTrue(puzzle.RingUnlocked(0));
            Assert.IsFalse(puzzle.RingUnlocked(0), "a ring comes out once");
            Assert.AreEqual(0, puzzle.RingsLocked);
        }

        [Test]
        public void RingUnlocked_AfterLit_Refused()
        {
            LightWick();
            LockRings();
            puzzle.LensUpdate(0f);
            Assert.IsTrue(puzzle.IsLit);
            Assert.IsFalse(puzzle.RingUnlocked(0));
            Assert.AreEqual(3, puzzle.RingsLocked);
        }

        [Test]
        public void RingLocked_PutBackAfterRemoval_NoRepeatedLine()
        {
            LightWick();
            LockRings();
            lines.Clear();
            puzzle.RingUnlocked(0);
            puzzle.RingUnlocked(2);
            puzzle.RingLocked(2);
            puzzle.RingLocked(0);
            CollectionAssert.IsEmpty(lines, "praise and 'face the sea' are said once per count");
            Assert.AreEqual(7, puzzle.HintStep);
        }

        [Test]
        public void RingLocked_CompletedWithoutFlameThenAgainWithFlame_SaysFaceTheSeaOnce()
        {
            // Review 2026-12-12: the first completion (no fire) must not swallow "face the sea" later.
            LockRings();
            puzzle.RingUnlocked(0);
            LightWick();
            lines.Clear();
            puzzle.RingLocked(0);
            puzzle.RingUnlocked(0);
            puzzle.RingLocked(0);
            CollectionAssert.AreEqual(new[] { PuzzleLine.FaceTheSea }, lines);
        }

        [Test]
        public void RingLocked_PutBackWithLensAimed_LightsTheLamp()
        {
            LightWick();
            LockRings();
            puzzle.RingUnlocked(1);
            puzzle.LensUpdate(0f);
            Assert.IsFalse(puzzle.IsLit, "a panel is missing");
            puzzle.RingLocked(1);
            Assert.IsTrue(puzzle.IsLit);
            Assert.AreEqual(1, litCount);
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
