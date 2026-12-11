using MyVrGame.Rowing;
using NUnit.Framework;

namespace MyVrGame.Rowing.Tests
{
    public sealed class BladeFeedbackLogicTests
    {
        private const float Dt = 1f / 72f;

        private static BladeFrame Out() => new BladeFrame { InWater = false };

        private static BladeFrame In(float speed, float force) =>
            new BladeFrame { InWater = true, RelativeSpeed = speed, Force = force };

        [Test]
        public void Entry_StartsEverythingInTheSameStep()
        {
            var logic = new BladeFeedbackLogic(new BladeFeedbackSettings());
            logic.Step(Out(), Dt, out FeedbackFrame f0);
            Assert.IsFalse(f0.Entered);
            logic.Step(In(1.2f, 40f), Dt, out FeedbackFrame f);
            Assert.IsTrue(f.Entered, "0 frames of logic latency");
            Assert.That(f.HapticAmplitude, Is.InRange(0.6f, 1.0f));
            Assert.AreEqual(0.06f, f.HapticSeconds, 1e-6f);
            Assert.AreEqual(2, f.Ripples, "≤ 2 decals per entry (09-performance.md)");
            Assert.GreaterOrEqual(f.PlunkVariant, 0);
            Assert.Greater(f.SplashParticles, 0);
        }

        [Test]
        public void EntryHaptic_ScalesWithSpeed_Within06To10()
        {
            var s = new BladeFeedbackSettings();
            float Amp(float speed)
            {
                var l = new BladeFeedbackLogic(s);
                l.Step(In(speed, 0f), Dt, out FeedbackFrame f);
                return f.HapticAmplitude;
            }
            Assert.AreEqual(0.6f, Amp(0f), 1e-5f);
            Assert.AreEqual(1.0f, Amp(10f), 1e-5f);
            Assert.Less(Amp(0.6f), Amp(1.6f));
        }

        [Test]
        public void Pull_HapticProportionalToForce_025To07_RipplesEveryHalfSecond()
        {
            var logic = new BladeFeedbackLogic(new BladeFeedbackSettings());
            logic.Step(In(1f, 0f), Dt, out _);
            logic.Step(In(1f, 2f), Dt, out FeedbackFrame weak);
            Assert.AreEqual(0f, weak.HapticAmplitude, "below the minimum force: no drag haptic");
            // The first steps of a pull are in the "on" half of the pulse.
            logic.Step(In(1f, 60f), Dt, out FeedbackFrame mid);
            Assert.AreEqual(0.475f, mid.HapticAmplitude, 1e-4f);
            logic.Step(In(1f, 1000f), Dt, out FeedbackFrame strong);
            Assert.AreEqual(0.7f, strong.HapticAmplitude, 1e-5f);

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
            var logic = new BladeFeedbackLogic(new BladeFeedbackSettings());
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
            var logic = new BladeFeedbackLogic(new BladeFeedbackSettings());
            int[] seen = new int[4];
            for (int i = 0; i < 4; i++)
            {
                logic.Step(In(1f, 0f), Dt, out FeedbackFrame f);
                seen[i] = f.PlunkVariant;
                logic.Step(Out(), Dt, out _);
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0 }, seen);
        }

        [Test]
        public void Pull_HapticIsPulsed_About13TimesASecond_HalfOfTheTimeOn()
        {
            var logic = new BladeFeedbackLogic(new BladeFeedbackSettings());
            logic.Step(In(1f, 0f), Dt, out _);
            int on = 0, risingEdges = 0;
            bool wasOn = false;
            for (int i = 0; i < 72; i++)
            {
                logic.Step(In(1f, 80f), Dt, out FeedbackFrame f);
                bool isOn = f.HapticAmplitude > 0f;
                on += isOn ? 1 : 0;
                risingEdges += isOn && !wasOn ? 1 : 0;
                wasOn = isOn;
                if (isOn)
                {
                    Assert.LessOrEqual(f.HapticSeconds, Dt + 1e-3f, "one step long: the gaps stay silent");
                }
            }
            Assert.That(risingEdges, Is.InRange(12, 14), "pulses in 1 s");
            Assert.That(on, Is.InRange(30, 42), "about half of the steps are on");
        }

        [Test]
        public void ImpactAmplitude_NothingForAScrape_ThenLowToFull()
        {
            Assert.AreEqual(0f, ImpactHapticMath.Amplitude(0.2f, 0.5f, 8f, 0.5f));
            Assert.AreEqual(0.5f, ImpactHapticMath.Amplitude(0.5f, 0.5f, 8f, 0.5f), 1e-5f);
            Assert.AreEqual(1f, ImpactHapticMath.Amplitude(50f, 0.5f, 8f, 0.5f), 1e-5f);
            Assert.Less(ImpactHapticMath.Amplitude(2f, 0.5f, 8f, 0.5f), ImpactHapticMath.Amplitude(6f, 0.5f, 8f, 0.5f));
            Assert.AreEqual(0f, ImpactHapticMath.Amplitude(float.NaN, 0.5f, 8f, 0.5f));
        }
    }
}
