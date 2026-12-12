using System.Collections.Generic;
using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>Line file format, Wit intent mapping and priority (team sheet O5 notes), transcript topics, and the
    /// lamp puzzle step (O6: flame and rings in either order).</summary>
    public sealed class RadioParsingTests
    {
        [Test]
        public void Parse_ValidFile_GroupsTakesByPoolInFileOrder()
        {
            RadioLineBook book = RadioLineBook.Parse("# comment\n\nI01/1\tHello.\r\nI01/2\tHi there.\nI02.Rowing/1\tRow.\n");
            Assert.IsEmpty(book.Errors);
            Assert.AreEqual(2, book.Count("I01"));
            Assert.AreEqual("I01/2", book.Key("I01", 1));
            Assert.AreEqual("Hi there.", book.Text("I01/2"));
            Assert.AreEqual(1, book.Count("I02.Rowing"));
            Assert.AreEqual(0, book.Count("I03"));
        }

        [Test]
        public void Parse_BadLines_ReportedNotThrown()
        {
            RadioLineBook book = RadioLineBook.Parse("I01/1 no tab\nnoslash\ttext\nI01/1\tA\nI01/1\tB\nI02/\tx\n");
            Assert.AreEqual(4, book.Errors.Count, string.Join("\n", book.Errors));
            Assert.AreEqual("A", book.Text("I01/1"));
        }

        [Test]
        public void ClipName_KeyMadeFileSafe()
        {
            Assert.AreEqual("I02_Rowing_3", RadioLineBook.ClipName("I02.Rowing/3"));
        }

        [Test]
        public void FromWitName_EveryIntentRoundTrips()
        {
            for (int i = 1; i <= (int)RadioIntent.Discomfort; i++)
            {
                var intent = (RadioIntent)i;
                Assert.AreEqual(intent, RadioIntents.FromWitName(RadioIntents.ToWitName(intent)));
            }
            Assert.AreEqual(RadioIntent.None, RadioIntents.FromWitName("wit$get_weather"));
            Assert.AreEqual(RadioIntent.Greet, RadioIntents.FromWitName("GREET"));
        }

        private static RadioIntent Resolve(string transcript, params (string, float)[] c)
        {
            var list = new List<IntentCandidate>();
            foreach ((string name, float conf) in c) list.Add(new IntentCandidate(name, conf));
            return IntentResolver.Resolve(transcript, list);
        }

        [Test]
        public void Resolve_MostConfidentWins()
        {
            Assert.AreEqual(RadioIntent.Memories, Resolve("tell me", ("greet", 0.7f), ("memories", 0.9f)));
        }

        [Test]
        public void Resolve_DiscomfortBeatsEverythingAboveTheFloor()
        {
            Assert.AreEqual(RadioIntent.Discomfort, Resolve("dizzy, what now", ("what_next", 0.95f), ("discomfort", 0.61f)));
        }

        [Test]
        public void Resolve_PuzzleThenWhatNextBeatOtherIntents()
        {
            Assert.AreEqual(RadioIntent.PuzzleHelp, Resolve("x", ("greet", 0.99f), ("what_next", 0.9f), ("puzzle_help", 0.7f)));
            Assert.AreEqual(RadioIntent.WhatNext, Resolve("x", ("greet", 0.99f), ("what_next", 0.7f)));
        }

        [Test]
        public void Resolve_BelowConfidenceFloorOrUnknownOrNoWords_Unclear()
        {
            Assert.AreEqual(RadioIntent.Unclear, Resolve("hmm", ("greet", IntentResolver.MinConfidence - 0.01f)));
            Assert.AreEqual(RadioIntent.Unclear, Resolve("hmm", ("discomfort", float.NaN)));
            Assert.AreEqual(RadioIntent.Unclear, Resolve("hmm", ("unknown_intent", 0.99f)));
            Assert.AreEqual(RadioIntent.Unclear, Resolve("   ", ("greet", 0.99f)));
            Assert.AreEqual(RadioIntent.Unclear, IntentResolver.Resolve("hi", null));
        }

        [TestCase("How do I TURN left?", true)]
        [TestCase("return the ring", false)]
        [TestCase("turning", false)]
        public void Mentions_WholeWordsOnly(string transcript, bool expected)
        {
            Assert.AreEqual(expected, RadioTopics.Mentions(transcript, new[] { "turn" }));
        }

        [Test]
        public void Mentions_PhraseWithApostrophe()
        {
            Assert.IsTrue(RadioTopics.Mentions("the boat won't move!", RadioTopics.Stuck));
            Assert.IsFalse(RadioTopics.Mentions("is there a hint for me", RadioTopics.DoForMe));
            Assert.IsTrue(RadioTopics.Mentions("The boat WON\u2019T move", RadioTopics.Stuck));
            Assert.IsTrue(RadioTopics.Mentions("how do I do a u-turn", RadioTopics.TurnAround));
        }

        private static RadioStep Step(bool box, bool match, int strikes, bool wick, int rings, bool lens, out bool noFlame)
        {
            var p = new LampPuzzleProgress
            {
                BoxOpened = box, MatchInHand = match, Strikes = strikes, WickLit = wick, RingsLocked = rings, LensAligned = lens,
            };
            return LampPuzzleSteps.StepFor(p, out noFlame);
        }

        [Test]
        public void StepFor_FlameFirstPath()
        {
            Assert.AreEqual(RadioStep.FindMatches, Step(false, false, 0, false, 0, false, out _));
            Assert.AreEqual(RadioStep.OpenBox, Step(true, false, 0, false, 0, false, out _));
            Assert.AreEqual(RadioStep.StrikeMatch, Step(true, true, 0, false, 0, false, out _));
            Assert.AreEqual(RadioStep.StrikeMatch, Step(true, false, 1, false, 0, false, out _));
            Assert.AreEqual(RadioStep.Mirror, Step(true, false, LampPuzzleSteps.StrikesBeforeMirror, false, 0, false, out _));
            Assert.AreEqual(RadioStep.Fresnel1, Step(true, false, 2, true, 0, false, out _));
            Assert.AreEqual(RadioStep.Fresnel3, Step(true, false, 2, true, 2, false, out _));
            Assert.AreEqual(RadioStep.RotateLens, Step(true, false, 2, true, 3, false, out _));
            Assert.AreEqual(RadioStep.None, Step(true, false, 2, true, 3, true, out _));
        }

        [Test]
        public void StepFor_RingsFirstPath()
        {
            Assert.AreEqual(RadioStep.Fresnel2, Step(false, false, 0, false, 1, false, out bool noFlame));
            Assert.IsFalse(noFlame);
            Assert.AreEqual(RadioStep.FindMatches, Step(false, false, 0, false, 3, false, out noFlame));
            Assert.IsTrue(noFlame, "all rings in, no flame: the 'glass is in, but no flame' opener");
            Assert.AreEqual(RadioStep.Mirror, Step(true, false, 2, false, 3, false, out noFlame));
            Assert.IsTrue(noFlame);
        }
    }
}
