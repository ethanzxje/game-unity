using MyVrGame.Radio;
using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>Hint and idle rules (02-gameplay.md §10) and intent priority (§9).</summary>
    public sealed class HintSystemTests
    {
        private HintSystem hints;

        [SetUp]
        public void SetUp()
        {
            hints = new HintSystem(HintRules.Default);
            hints.SetStep("puzzle.1", false);
        }

        [Test]
        public void Ask_EachAskMovesUpOneLevel_StaysAtThree()
        {
            Assert.AreEqual(1, hints.Ask(Intent.I02WhatNext).Level);
            Assert.AreEqual(2, hints.Ask(Intent.I04PuzzleHelp).Level);
            Assert.AreEqual(3, hints.Ask(Intent.I02WhatNext).Level);
            RadioReply r = hints.Ask(Intent.I02WhatNext);
            Assert.AreEqual(ReplyKind.Hint, r.Kind);
            Assert.AreEqual(3, r.Level);
            Assert.AreEqual("puzzle.1", r.Step);
        }

        [Test]
        public void SetStep_NewStep_ResetsToLevelOne()
        {
            hints.Ask(Intent.I02WhatNext);
            hints.Ask(Intent.I02WhatNext);
            hints.SetStep("puzzle.2", false);
            Assert.AreEqual(1, hints.Ask(Intent.I02WhatNext).Level);
        }

        [Test]
        public void SetStep_SameStepAgain_KeepsLevel()
        {
            hints.Ask(Intent.I02WhatNext);
            hints.SetStep("puzzle.1", false);
            Assert.AreEqual(2, hints.Ask(Intent.I02WhatNext).Level);
        }

        [Test]
        public void Ask_Skip_EncouragementPlusNextLevel()
        {
            RadioReply r = hints.Ask(Intent.I05HintOrSkip);
            Assert.AreEqual(ReplyKind.Hint, r.Kind);
            Assert.IsTrue(r.Encourage);
            Assert.AreEqual(1, r.Level);
        }

        [Test]
        public void Ask_MusicBoxStep_LevelThreeDirectly()
        {
            hints.SetStep("keepsake.find", true);
            Assert.AreEqual(3, hints.Ask(Intent.I08Keepsake).Level);
        }

        [Test]
        public void Ask_UnknownIntent_FallsBackToHintForStep()
        {
            RadioReply r = hints.Ask(Intent.I16OffTopic);
            Assert.AreEqual(ReplyKind.Intent, r.Kind);
            Assert.AreEqual(Intent.I16OffTopic, r.Intent);
            Assert.AreEqual(ReplyKind.Hint, hints.Ask(Intent.None).Kind);
        }

        [Test]
        public void Ask_StormMotherOtherLights_ThatsForLater()
        {
            Assert.AreEqual(ReplyKind.Later, hints.Ask(Intent.I10StormyNight).Kind);
            Assert.AreEqual(ReplyKind.Later, hints.Ask(Intent.I21MotherFamily).Kind);
        }

        [Test]
        public void Ask_RepeatAndUnclear()
        {
            Assert.AreEqual(ReplyKind.Repeat, hints.Ask(Intent.I18Repeat).Kind);
            Assert.AreEqual(ReplyKind.Unclear, hints.Ask(Intent.I17Unclear).Kind);
        }

        [Test]
        public void Priority_DizzyWinsOverEverything()
        {
            Assert.AreEqual(Intent.I22DizzyTired, IntentPriority.Pick(Intent.I02WhatNext, Intent.I22DizzyTired));
            Assert.AreEqual(Intent.I04PuzzleHelp, IntentPriority.Pick(Intent.I09Lighthouses, Intent.I04PuzzleHelp));
            Assert.AreEqual(Intent.I09Lighthouses, IntentPriority.Pick(Intent.I17Unclear, Intent.I09Lighthouses));
        }

        [Test]
        public void Tick_IdleTwentySeconds_CheckInNotHint_ThenFortyMore_ThenSilent()
        {
            Assert.IsFalse(hints.Tick(19.9f));
            Assert.IsTrue(hints.Tick(0.2f), "first check-in at 20 s");
            Assert.IsFalse(hints.Tick(39.8f));
            Assert.IsTrue(hints.Tick(0.3f), "second check-in 40 s after the first");
            Assert.IsFalse(hints.Tick(500f), "max 2 per step");
            hints.SetStep("puzzle.2", false);
            Assert.IsTrue(hints.Tick(20.1f), "a new step re-arms");
        }

        [Test]
        public void Progress_ResetsIdleTimer()
        {
            hints.Tick(15f);
            hints.Progress();
            Assert.IsFalse(hints.Tick(15f));
        }

        [Test]
        public void Ask_ResetsIdleTimer()
        {
            hints.Tick(15f);
            hints.Ask(Intent.I02WhatNext);
            Assert.IsFalse(hints.Tick(15f));
        }

        [Test]
        public void LinePicker_NeverRepeatsLastLine()
        {
            var picker = new LinePicker(4);
            int last = picker.Next(0, 3);
            for (int i = 0; i < 20; i++)
            {
                int v = picker.Next(0, 3);
                Assert.AreNotEqual(last, v);
                last = v;
            }
            Assert.AreEqual(0, picker.Next(1, 1), "a single variant repeats");
        }

        [Test]
        public void StubClassifier_EnglishWords()
        {
            var c = new StubIntentClassifier();
            Assert.AreEqual(Intent.I01Greeting, c.Classify("hello"));
            Assert.AreEqual(Intent.I05HintOrSkip, c.Classify(" Hint "));
            Assert.AreEqual(Intent.I02WhatNext, c.Classify("next"));
            Assert.AreEqual(Intent.I15ThanksBye, c.Classify("thank you"));
            Assert.AreEqual(Intent.I17Unclear, c.Classify(""));
            Assert.AreEqual(Intent.None, c.Classify("xyz qwe"));
        }
    }
}
