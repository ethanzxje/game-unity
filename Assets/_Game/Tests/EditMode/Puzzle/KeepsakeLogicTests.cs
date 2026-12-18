using System.Collections.Generic;
using MyVrGame.Puzzle;
using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Light comes on → find the music box → wind it (02-gameplay.md §6, 03-content.md §3).</summary>
    public sealed class KeepsakeLogicTests
    {
        private KeepsakeLogic logic;
        private readonly List<KeepsakeCue> cues = new List<KeepsakeCue>();

        [SetUp]
        public void SetUp()
        {
            logic = new KeepsakeLogic(KeepsakeRules.Default);
            cues.Clear();
            logic.Cue += c => cues.Add(c);
        }

        [Test]
        public void BeforeLight_BoxHiddenAndNotGrabbable()
        {
            Assert.IsFalse(logic.BoxVisible);
            Assert.IsFalse(logic.KeyGrabbable);
            logic.Tick(true, 5f);
            CollectionAssert.IsEmpty(cues);
        }

        [Test]
        public void LightOn_LeftSomethingLineAfterSilence_SequenceEndsWithinFifteenToTwenty()
        {
            logic.LightOn();
            Assert.IsTrue(logic.BoxVisible);
            float t = 0f;
            float lineAt = -1f, endAt = -1f;
            while (t < 30f && endAt < 0f)
            {
                logic.Tick(false, 0.1f);
                t += 0.1f;
                if (lineAt < 0f && cues.Contains(KeepsakeCue.LeftSomethingLine)) lineAt = t;
                if (cues.Contains(KeepsakeCue.LightSequenceFinished)) endAt = t;
            }
            Assert.Greater(lineAt, 3f, "a few seconds of silence first");
            Assert.That(endAt, Is.InRange(15f, 20f), "02-gameplay.md scene 6: 15–20 s");
        }

        [Test]
        public void WindingOnReveal_AdvancesInOrderAndCountsTheFirstTurn()
        {
            logic.Cue += cue =>
            {
                if (cue == KeepsakeCue.Seen) logic.BeginKeepsake();
            };
            logic.LightOn();
            Assert.IsTrue(logic.KeyGrabbable);
            logic.TurnKey(0f);
            CollectionAssert.IsEmpty(cues);
            logic.TurnKey(120f);
            Assert.AreEqual(120f, logic.KeyTurnDegrees);
            logic.TurnKey(240f);
            CollectionAssert.AreEqual(new[] { KeepsakeCue.LightSequenceFinished, KeepsakeCue.Seen,
                KeepsakeCue.RememberLine, KeepsakeCue.Opened }, cues);
        }

        [Test]
        public void FindKeepsake_InViewOneSecond_Seen()
        {
            logic.LightOn();
            logic.Tick(false, 20f);
            cues.Clear();
            logic.Tick(true, 0.6f);
            logic.Tick(false, 0.1f);
            logic.Tick(true, 0.6f);
            CollectionAssert.DoesNotContain(cues, KeepsakeCue.Seen, "view must be continuous");
            logic.Tick(true, 0.5f);
            Assert.Contains(KeepsakeCue.Seen, cues);
        }

        [Test]
        public void Keepsake_RememberThenWindItUpThreeSecondsLater()
        {
            DriveToKeepsake();
            Assert.AreEqual(KeepsakeCue.RememberLine, cues[0]);
            logic.Tick(false, 2.9f);
            Assert.AreEqual(1, cues.Count);
            logic.Tick(false, 0.2f);
            Assert.AreEqual(KeepsakeCue.WindItUpLine, cues[1]);
            Assert.IsTrue(logic.KeyGrabbable);
        }

        [Test]
        public void TurnKey_OneFullTurn_NotchesThenOpened()
        {
            DriveToKeepsake();
            cues.Clear();
            int notches = 0;
            logic.Notch += () => notches++;
            for (int i = 0; i < 36; i++)
            {
                logic.TurnKey(10f);
            }
            Assert.AreEqual(KeepsakeRules.Default.Notches, notches);
            Assert.AreEqual(1, cues.FindAll(c => c == KeepsakeCue.Opened).Count);
            Assert.IsFalse(logic.KeyGrabbable);
            logic.TurnKey(90f);
            Assert.AreEqual(1, cues.FindAll(c => c == KeepsakeCue.Opened).Count, "opens once");
        }

        [Test]
        public void TurnKey_Backwards_DoesNotCount()
        {
            DriveToKeepsake();
            cues.Clear();
            logic.TurnKey(-400f);
            Assert.AreEqual(0f, logic.KeyTurnDegrees, 1e-4f);
            CollectionAssert.DoesNotContain(cues, KeepsakeCue.Opened);
        }

        private void DriveToKeepsake()
        {
            logic.LightOn();
            logic.Tick(false, 20f);
            logic.Tick(true, 1.1f);
            cues.Clear();
            logic.BeginKeepsake();
        }
    }
}
