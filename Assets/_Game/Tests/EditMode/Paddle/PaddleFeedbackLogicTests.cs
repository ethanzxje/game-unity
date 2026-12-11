using MyVrGame.Paddle;
using NUnit.Framework;

namespace MyVrGame.Paddle.Tests
{
    public sealed class PaddleFeedbackLogicTests
    {
        private const float Dt = 1f / 72f;

        private static BladeFrame Out() => new BladeFrame { InWater = false };

        private static BladeFrame In(float speed, float force) =>
            new BladeFrame { InWater = true, RelativeSpeed = speed, Force = force };

        [Test]
        public void Entry_StartsEverythingInTheSameStep()
        {
            var logic = new PaddleFeedbackLogic(new PaddleFeedbackSettings());
            logic.Step(Out(), Dt, out FeedbackFrame f0);
            Assert.IsFalse(f0.Entered);
            logic.Step(In(1.2f, 40f), Dt, out FeedbackFrame f);
            Assert.IsTrue(f.Entered, "0 frames of logic latency");
            Assert.That(f.HapticAmplitude, Is.InRange(0.4f, 0.8f));
            Assert.AreEqual(0.04f, f.HapticSeconds, 1e-6f);
            Assert.AreEqual(2, f.Ripples, "≤ 2 decals per entry (09-performance.md)");
            Assert.GreaterOrEqual(f.PlunkVariant, 0);
            Assert.Greater(f.SplashParticles, 0);
        }

        [Test]
        public void EntryHaptic_ScalesWithSpeed_Within04To08()
        {
            var s = new PaddleFeedbackSettings();
            float Amp(float speed)
            {
                var l = new PaddleFeedbackLogic(s);
                l.Step(In(speed, 0f), Dt, out FeedbackFrame f);
                return f.HapticAmplitude;
            }
            Assert.AreEqual(0.4f, Amp(0f), 1e-5f);
            Assert.AreEqual(0.8f, Amp(10f), 1e-5f);
            Assert.Less(Amp(0.6f), Amp(1.6f));
        }

        [Test]
        public void Pull_HapticProportionalToForce_01To04_RipplesEveryHalfSecond()
        {
            var logic = new PaddleFeedbackLogic(new PaddleFeedbackSettings());
            logic.Step(In(1f, 0f), Dt, out _);
            logic.Step(In(1f, 2f), Dt, out FeedbackFrame weak);
            Assert.AreEqual(0f, weak.HapticAmplitude, "below the minimum force: no drag haptic");
            logic.Step(In(1f, 60f), Dt, out FeedbackFrame mid);
            Assert.AreEqual(0.25f, mid.HapticAmplitude, 1e-4f);
            logic.Step(In(1f, 1000f), Dt, out FeedbackFrame strong);
            Assert.AreEqual(0.4f, strong.HapticAmplitude, 1e-5f);

            int ripples = 0;
            for (int i = 0; i < 72; i++)
            {
                logic.Step(In(1f, 60f), Dt, out FeedbackFrame f);
                ripples += f.Ripples;
            }
            Assert.AreEqual(2, ripples, "1 ripple per 0.5 s of pull");
        }

        [Test]
        public void Exit_TickThenDripsForOneSecond_ThenSilence()
        {
            var logic = new PaddleFeedbackLogic(new PaddleFeedbackSettings());
            logic.Step(In(1f, 50f), Dt, out _);
            logic.Step(Out(), Dt, out FeedbackFrame exit);
            Assert.IsTrue(exit.Exited);
            Assert.AreEqual(0.15f, exit.HapticAmplitude, 1e-6f);
            Assert.AreEqual(0.02f, exit.HapticSeconds, 1e-6f);
            int drips = exit.DripParticles;
            int sounds = exit.DripSound ? 1 : 0;
            for (int i = 0; i < 72 * 2; i++)
            {
                logic.Step(Out(), Dt, out FeedbackFrame f);
                drips += f.DripParticles;
                sounds += f.DripSound ? 1 : 0;
                Assert.AreEqual(0f, f.HapticAmplitude);
            }
            Assert.That(drips, Is.InRange(10, 13), "12 drips/s for 1 s");
            Assert.That(sounds, Is.InRange(4, 5));
        }

        [Test]
        public void Plunk_CyclesThreeVariations()
        {
            var logic = new PaddleFeedbackLogic(new PaddleFeedbackSettings());
            int[] seen = new int[4];
            for (int i = 0; i < 4; i++)
            {
                logic.Step(In(1f, 0f), Dt, out FeedbackFrame f);
                seen[i] = f.PlunkVariant;
                logic.Step(Out(), Dt, out _);
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0 }, seen);
        }
    }
}
