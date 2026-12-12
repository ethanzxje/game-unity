using System;
using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>Team sheet O5 (radio AI rules, priority, fallback) and O6 (hints only when asked, 1 → 2 → 3 then 3
    /// again, new step from 1, music box at 3, check-ins after 20 s and 40 s more, at most 2 per step).</summary>
    public sealed class RadioBrainTests
    {
        private const string Book =
            "I01/1\thi a\nI01/2\thi b\nI01/3\thi c\n" +
            "I02.Matches/1\tmatches a\nI02.Matches/2\tmatches b\n" +
            "I02.Rowing/1\trow a\nI02.Rowing/2\trow b\n" +
            "HINT.FindMatches.L1/1\tf1a\nHINT.FindMatches.L1/2\tf1b\n" +
            "HINT.FindMatches.L2/1\tf2a\nHINT.FindMatches.L2/2\tf2b\n" +
            "HINT.FindMatches.L3/1\tf3a\nHINT.FindMatches.L3/2\tf3b\nHINT.FindMatches.L3/3\tf3c\n" +
            "HINT.Mirror.L1/1\tm1\nHINT.Mirror.L2/1\tm2\nHINT.Mirror.L3/1\tm3\n" +
            "HINT.RowTurn.L1/1\tt1\nHINT.RowTurn.L2/1\tt2\nHINT.RowTurn.L3/1\tt3\n" +
            "HINT.FindMusicBox.L3/1\tbox3\n" +
            "HINT.LensNoFlame/1\tno flame\n" +
            "I02.MusicBox/1\tbox\n" +
            "CHECKIN/1\tc1\nCHECKIN/2\tc2\nCHECKIN/3\tc3\n" +
            "I03.Straight/1\tstraight\nI03.Turn/1\tturn\nI03.TurnAround/1\taround\nI03.Stuck/1\tstuck\n" +
            "I04.Dropped/1\tdropped\n" +
            "I05.Hint/1\thint opener\nI05.Skip/1\tskip opener\nI05.DoForMe/1\tcan't touch\n" +
            "I06.Correct/1\tright\nI06.NotYet/1\tnot yet\n" +
            "I12.Memories/1\tmem1\nI12.Memories/2\tmem2\nI12.Father/1\tfather\n" +
            "I15/1\tok\nI17/1\tsignal weak\nI18/1\tagain\nI20.Sad/1\tsad\nI20.Happy/1\thappy\nI22/1\trest\n";

        private RadioBrain brain;

        [SetUp]
        public void SetUp()
        {
            RadioLineBook book = RadioLineBook.Parse(Book);
            Assert.IsEmpty(book.Errors);
            brain = new RadioBrain(book, 1234);
        }

        private static string Pool(string key) => key.Substring(0, key.LastIndexOf('/'));

        [Test]
        public void Answer_WhatNextAskedRepeatedly_GoesUpOneLevelEachTimeThenStaysAtThree()
        {
            brain.SetStep(RadioStep.FindMatches);
            Assert.AreEqual("HINT.FindMatches.L1", Pool(brain.Answer(RadioIntent.WhatNext, "what now")[0]));
            Assert.AreEqual("HINT.FindMatches.L2", Pool(brain.Answer(RadioIntent.WhatNext, "what now")[0]));
            Assert.AreEqual("HINT.FindMatches.L3", Pool(brain.Answer(RadioIntent.WhatNext, "what now")[0]));
            Assert.AreEqual("HINT.FindMatches.L3", Pool(brain.Answer(RadioIntent.WhatNext, "what now")[0]));
            Assert.AreEqual(3, brain.HintLevel);
        }

        [Test]
        public void Answer_LevelThreeRepeated_NeverSaysTheSameTakeTwiceInARow()
        {
            brain.SetStep(RadioStep.FindMatches);
            brain.Answer(RadioIntent.WhatNext, "");
            brain.Answer(RadioIntent.WhatNext, "");
            string previous = brain.Answer(RadioIntent.WhatNext, "")[0];
            for (int i = 0; i < 30; i++)
            {
                string now = brain.Answer(RadioIntent.WhatNext, "")[0];
                Assert.AreNotEqual(previous, now, "take repeated at ask " + i);
                previous = now;
            }
        }

        [Test]
        public void SetStep_NewStep_HintStartsAtLevelOneAgain()
        {
            brain.SetStep(RadioStep.FindMatches);
            brain.Answer(RadioIntent.WhatNext, "");
            brain.Answer(RadioIntent.WhatNext, "");
            brain.SetStep(RadioStep.Mirror);
            Assert.AreEqual("HINT.Mirror.L1/1", brain.Answer(RadioIntent.PuzzleHelp, "it won't light")[0]);
        }

        [Test]
        public void SetStep_SameStepAgain_KeepsTheHintLevel()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Answer(RadioIntent.WhatNext, "");
            brain.SetStep(RadioStep.Mirror);
            Assert.AreEqual("HINT.Mirror.L2/1", brain.Answer(RadioIntent.WhatNext, "")[0]);
        }

        [Test]
        public void Answer_MusicBoxStep_GivesLevelThreeAtOnce()
        {
            brain.SetStep(RadioStep.FindMusicBox);
            Assert.AreEqual("HINT.FindMusicBox.L3/1", brain.Answer(RadioIntent.WhatNext, "where is it")[0]);
        }

        [Test]
        public void Answer_AskHint_OpenerThenHint()
        {
            brain.SetStep(RadioStep.Mirror);
            RadioReply reply = brain.Answer(RadioIntent.AskHint, "give me a hint");
            Assert.AreEqual(2, reply.Count);
            Assert.AreEqual("I05.Hint/1", reply[0]);
            Assert.AreEqual("HINT.Mirror.L1/1", reply[1]);
        }

        [Test]
        public void Answer_AskToSkip_SkipOpenerAndStillOnlyAHint()
        {
            brain.SetStep(RadioStep.Mirror);
            RadioReply reply = brain.Answer(RadioIntent.AskHint, "can I just skip this");
            Assert.AreEqual("I05.Skip/1", reply[0]);
            Assert.AreEqual("HINT.Mirror.L1/1", reply[1]);
        }

        [Test]
        public void Answer_AskToDoItForMe_FatherCannotTouchAndNoHintLevelUsed()
        {
            brain.SetStep(RadioStep.Mirror);
            RadioReply reply = brain.Answer(RadioIntent.AskHint, "can you do it for me");
            Assert.AreEqual("I05.DoForMe/1", reply[0]);
            Assert.AreEqual(1, reply.Count);
            Assert.AreEqual(0, brain.HintLevel);
        }

        [Test]
        public void Answer_DroppedSomething_ReassuresWithoutHint()
        {
            brain.SetStep(RadioStep.Mirror);
            Assert.AreEqual("I04.Dropped/1", brain.Answer(RadioIntent.PuzzleHelp, "I dropped the ring")[0]);
            Assert.AreEqual(0, brain.HintLevel);
        }

        [Test]
        public void Answer_CheckProgressRightAfterProgress_Praises()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Tick(RadioBrain.PraiseWindowSeconds - 1f, out _);
            Assert.AreEqual("I06.Correct/1", brain.Answer(RadioIntent.CheckProgress, "is this right")[0]);
        }

        [Test]
        public void Answer_CheckProgressLongAfterProgress_NotYetPlusNextHint()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Tick(RadioBrain.PraiseWindowSeconds + 1f, out _);
            RadioReply reply = brain.Answer(RadioIntent.CheckProgress, "is this right");
            Assert.AreEqual("I06.NotYet/1", reply[0]);
            Assert.AreEqual("HINT.Mirror.L1/1", reply[1]);
        }

        [Test]
        public void Answer_RowingQuestionInTutorialStep_UsesTheHintLadder()
        {
            brain.SetStep(RadioStep.RowTurn);
            Assert.AreEqual("HINT.RowTurn.L1/1", brain.Answer(RadioIntent.Rowing, "how do I turn")[0]);
        }

        [TestCase("how do I turn around", "I03.TurnAround/1")]
        [TestCase("the boat is stuck", "I03.Stuck/1")]
        [TestCase("how do I go left", "I03.Turn/1")]
        [TestCase("how do I row", "I03.Straight/1")]
        public void Answer_RowingQuestionWhileCrossing_PicksTheSituation(string transcript, string expected)
        {
            brain.SetStep(RadioStep.RowToLighthouse);
            Assert.AreEqual(expected, brain.Answer(RadioIntent.Rowing, transcript)[0]);
        }

        [Test]
        public void Answer_GlassInButNoFlame_FirstHintStartsWithNoFlameLine()
        {
            brain.SetStep(RadioStep.Mirror, glassInButNoFlame: true);
            RadioReply first = brain.Answer(RadioIntent.WhatNext, "");
            Assert.AreEqual("HINT.LensNoFlame/1", first[0]);
            Assert.AreEqual("HINT.Mirror.L1/1", first[1]);
            RadioReply second = brain.Answer(RadioIntent.WhatNext, "");
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual("HINT.Mirror.L2/1", second[0]);
        }

        [Test]
        public void Answer_StepWithoutHints_WhatNextUsesTheStepLine()
        {
            brain.SetStep(RadioStep.RowToLighthouse);
            Assert.AreEqual("I02.Rowing", Pool(brain.Answer(RadioIntent.WhatNext, "where do I go")[0]));
        }

        [Test]
        public void Answer_IntentOutsideTheList_LeadsBackToTheTask()
        {
            brain.SetStep(RadioStep.FindMatches);
            Assert.AreEqual("I02.Matches", Pool(brain.Answer(RadioIntent.None, "what's for dinner")[0]));
        }

        [Test]
        public void Answer_Discomfort_Rest()
        {
            brain.SetStep(RadioStep.RowStraight);
            Assert.AreEqual("I22/1", brain.Answer(RadioIntent.Discomfort, "I feel dizzy")[0]);
        }

        [TestCase("I feel so sad", "I20.Sad/1")]
        [TestCase("I did it!", "I20.Happy/1")]
        public void Answer_PlayerEmotion_SadOrHappy(string transcript, string expected)
        {
            Assert.AreEqual(expected, brain.Answer(RadioIntent.PlayerEmotion, transcript)[0]);
        }

        [Test]
        public void Answer_MemoriesAskedTwice_TellsADifferentMemoryInOrder()
        {
            Assert.AreEqual("I12.Memories/1", brain.Answer(RadioIntent.Memories, "tell me a story")[0]);
            Assert.AreEqual("I12.Memories/2", brain.Answer(RadioIntent.Memories, "another one")[0]);
            Assert.AreEqual("I12.Memories/1", brain.Answer(RadioIntent.Memories, "one more")[0]);
        }

        [Test]
        public void Answer_QuestionAboutTheFather_FatherLine()
        {
            Assert.AreEqual("I12.Father/1", brain.Answer(RadioIntent.Memories, "are you afraid of the sea at night")[0]);
        }

        [Test]
        public void Answer_Repeat_OpenerThenTheLastLinesAgain()
        {
            brain.SetStep(RadioStep.Mirror);
            RadioReply said = brain.Answer(RadioIntent.AskHint, "hint");
            RadioReply again = brain.Answer(RadioIntent.Repeat, "say that again");
            Assert.AreEqual(3, again.Count);
            Assert.AreEqual("I18/1", again[0]);
            Assert.AreEqual(said[0], again[1]);
            Assert.AreEqual(said[1], again[2]);
            Assert.AreEqual(1, brain.HintLevel, "a repeat does not raise the hint level");
        }

        [Test]
        public void Answer_RepeatTwice_StillTheSameLines()
        {
            brain.SetStep(RadioStep.Mirror);
            RadioReply said = brain.Answer(RadioIntent.WhatNext, "");
            brain.Answer(RadioIntent.Repeat, "");
            Assert.AreEqual(said[0], brain.Answer(RadioIntent.Repeat, "")[1]);
        }

        [Test]
        public void Answer_RepeatBeforeAnythingWasSaid_DidNotHear()
        {
            Assert.AreEqual("I17/1", brain.Answer(RadioIntent.Repeat, "what?")[0]);
        }

        [Test]
        public void NoAnswer_InAStep_SaysTheStepLine()
        {
            brain.SetStep(RadioStep.FindMatches);
            Assert.AreEqual("I02.Matches", Pool(brain.NoAnswer()[0]));
        }

        [Test]
        public void NoAnswer_OutsideAnyStep_SignalWeak()
        {
            Assert.AreEqual("I17/1", brain.NoAnswer()[0]);
        }

        [Test]
        public void Tick_NoProgress_CheckInAfter20sThenAfter40sMoreThenSilent()
        {
            brain.SetStep(RadioStep.Mirror);
            Assert.IsFalse(brain.Tick(19.9f, out _));
            Assert.IsTrue(brain.Tick(0.2f, out RadioReply first));
            Assert.AreEqual("CHECKIN", Pool(first[0]));
            Assert.IsFalse(brain.Tick(39.9f, out _));
            Assert.IsTrue(brain.Tick(0.2f, out RadioReply second));
            Assert.AreNotEqual(first[0], second[0]);
            Assert.IsFalse(brain.Tick(600f, out _), "at most 2 check-ins per step");
        }

        [Test]
        public void Answer_RepeatAfterACheckIn_RepeatsTheCheckIn()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Answer(RadioIntent.Greet, "hi");
            brain.Tick(20.1f, out RadioReply checkIn);
            RadioReply again = brain.Answer(RadioIntent.Repeat, "what?");
            Assert.AreEqual(checkIn[0], again[1]);
        }

        [Test]
        public void Answer_PoolMissingFromTheFile_FallsBackToSayAgainNotSilence()
        {
            Assert.AreEqual("I17/1", brain.Answer(RadioIntent.StormNight, "what happened that night")[0]);
        }

        [Test]
        public void Tick_CheckInPoolMissing_DoesNotSpendTheCheckIns()
        {
            var bare = new RadioBrain(RadioLineBook.Parse("I17/1\tsay again\n"), 1);
            bare.SetStep(RadioStep.Mirror);
            Assert.IsFalse(bare.Tick(25f, out _));
            Assert.AreEqual(0, bare.CheckIns);
        }

        [Test]
        public void Tick_ProgressOrQuestion_RestartsTheIdleTimer()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Tick(15f, out _);
            brain.NotifyProgress();
            Assert.IsFalse(brain.Tick(15f, out _));
            brain.Answer(RadioIntent.Greet, "hello");
            Assert.IsFalse(brain.Tick(15f, out _));
            Assert.IsTrue(brain.Tick(5.1f, out _));
        }

        [Test]
        public void Tick_NewStep_CheckInsCountAgain()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Tick(20.1f, out _);
            brain.Tick(40.1f, out _);
            brain.SetStep(RadioStep.FindMatches);
            Assert.IsTrue(brain.Tick(20.1f, out _));
        }

        [Test]
        public void Tick_StepWithoutHints_NoCheckIn()
        {
            brain.SetStep(RadioStep.RowToLighthouse);
            Assert.IsFalse(brain.Tick(120f, out _));
        }

        [Test]
        public void Tick_NonPositiveOrNaNDelta_Ignored()
        {
            brain.SetStep(RadioStep.Mirror);
            Assert.IsFalse(brain.Tick(float.NaN, out _));
            Assert.IsFalse(brain.Tick(-30f, out _));
            Assert.IsFalse(brain.Tick(19f, out _));
        }

        [Test]
        public void Tick_WhenNothingFires_DoesNotAllocate()
        {
            brain.SetStep(RadioStep.Mirror);
            brain.Tick(0.01f, out _); // warm up
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) brain.Tick(0.01f, out _);
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
