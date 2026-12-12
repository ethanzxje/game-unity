using MyVrGame.Radio;
using NUnit.Framework;

namespace MyVrGame.Tests.EditMode.Radio
{
    public sealed class IntentResolverTests
    {
        private static IntentCandidate C(string name, float confidence) => new IntentCandidate(name, confidence);

        [Test]
        public void WitName_EveryIntentRoundTrips()
        {
            for (int i = 1; i <= (int)Intent.I22DizzyTired; i++)
            {
                var intent = (Intent)i;
                string name = IntentResolver.ToWitName(intent);
                Assert.IsNotEmpty(name, intent.ToString());
                Assert.AreEqual(intent, IntentResolver.FromWitName(name), name);
            }
            Assert.AreEqual(Intent.None, IntentResolver.FromWitName("nope"));
            Assert.AreEqual(Intent.None, IntentResolver.FromWitName(null));
        }

        [Test]
        public void Resolve_MostConfidentWinsAmongEqualRank()
        {
            Assert.AreEqual(Intent.I12Memories,
                IntentResolver.Resolve("tell me", new[] { C("greet", 0.7f), C("memories", 0.9f) }));
        }

        [Test]
        public void Resolve_DizzyBeatsEverythingAboveTheFloor()
        {
            Assert.AreEqual(Intent.I22DizzyTired,
                IntentResolver.Resolve("x", new[] { C("puzzle_help", 0.99f), C("discomfort", 0.61f) }));
        }

        [Test]
        public void Resolve_PuzzleOrWhatNextBeatOtherIntents()
        {
            Assert.AreEqual(Intent.I04PuzzleHelp,
                IntentResolver.Resolve("x", new[] { C("memories", 0.95f), C("puzzle_help", 0.65f) }));
            Assert.AreEqual(Intent.I02WhatNext,
                IntentResolver.Resolve("x", new[] { C("greet", 0.95f), C("what_next", 0.65f) }));
        }

        [Test]
        public void Resolve_BelowFloorUnknownNaNOrNoWords_Unclear()
        {
            Assert.AreEqual(Intent.I17Unclear, IntentResolver.Resolve("x", new[] { C("greet", 0.59f) }));
            Assert.AreEqual(Intent.I17Unclear, IntentResolver.Resolve("x", new[] { C("dance", 0.9f) }));
            Assert.AreEqual(Intent.I17Unclear, IntentResolver.Resolve("x", new[] { C("greet", float.NaN) }));
            Assert.AreEqual(Intent.I17Unclear, IntentResolver.Resolve("  ", new[] { C("greet", 0.9f) }));
            Assert.AreEqual(Intent.I17Unclear, IntentResolver.Resolve("x", null));
        }
    }
}
