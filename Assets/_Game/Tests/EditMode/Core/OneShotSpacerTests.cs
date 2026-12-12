using MyVrGame.Core.Audio;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    /// <summary>Repeated one-shots are spaced and alternate their variants (05-audio.md "Mix", user 2026-12-12).</summary>
    public sealed class OneShotSpacerTests
    {
        [Test]
        public void Request_First_PlaysVariantZero()
        {
            Assert.AreEqual(0, new OneShotSpacer(0.2f, 3).Request(0f));
        }

        [Test]
        public void Request_InsideTheGap_IsDropped()
        {
            var s = new OneShotSpacer(0.2f, 3);
            s.Request(1f);
            Assert.AreEqual(-1, s.Request(1.1f));
            Assert.AreEqual(-1, s.Request(1.19f));
        }

        [Test]
        public void Request_AfterDroppedOnes_GapCountsFromLastPlayed()
        {
            var s = new OneShotSpacer(0.2f, 1);
            s.Request(1f);
            s.Request(1.15f); // dropped: must not push the gap further
            Assert.AreEqual(0, s.Request(1.21f));
        }

        [Test]
        public void Request_PlayedInTurn_CyclesVariants()
        {
            var s = new OneShotSpacer(0.1f, 3);
            Assert.AreEqual(0, s.Request(0f));
            Assert.AreEqual(1, s.Request(0.15f));
            Assert.AreEqual(2, s.Request(0.3f));
            Assert.AreEqual(0, s.Request(0.45f));
        }

        [Test]
        public void Request_TwelveNotchesInFastTurn_PlaysFour()
        {
            // A full key turn (12 notches) in 0.6 s, a notch every 0.05 s: with a 0.14 s gap only every 3rd notch clicks.
            var s = new OneShotSpacer(0.14f, 3);
            int played = 0;
            for (int i = 0; i < 12; i++)
            {
                if (s.Request(i * 0.05f) >= 0)
                {
                    played++;
                }
            }
            Assert.AreEqual(4, played);
        }

        [Test]
        public void Constructor_BadArguments_AreClamped()
        {
            var s = new OneShotSpacer(-1f, 0);
            Assert.AreEqual(0f, s.MinInterval, 1e-6f);
            Assert.AreEqual(0, s.Request(0f));
            Assert.AreEqual(0, s.Request(0f));
        }
    }
}
