using MyVrGame.Rowing;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    public sealed class BladeFeedbackLogicTests
    {
        private const float Dt = 1f / 72f;

        private static BladeFrame Out() => new BladeFrame { InWater = false };

        private static BladeFrame In(float speed, float force) =>
            new BladeFrame { InWater = true, RelativeSpeed = speed, Force = force };

        [Test]
        public void VisualContact_SpawnsWhereTheLowerBladeEdgeCrossesTheWave()
        {
            BladeVisualContact contact = BladeVisualContact.FromBlade(
                new Vector3(2f, 0.1f, 7f), new Vector3(2f, 0.5f, 9f), Vector3.right * 0.1f,
                new Vector3(2f, 0.3f, 8f), 0.25f, Vector3.up);
            Assert.AreEqual(0.25f, contact.Point.y, 1e-5f);
            Assert.AreEqual(7.75f, contact.Point.z, 1e-5f);
            Assert.AreEqual(7f, contact.Drain.z, 1e-5f, "drips stay on the blade until emitted");
        }

        [Test]
        public void VisualContact_FollowsSlopedSurface_AndDrainsFromTheLowerEdge()
        {
            Vector3 normal = new Vector3(-0.15f, 1f, 0f).normalized;
            Vector3 probe = new Vector3(0f, 0.3f, 0f);
            BladeVisualContact contact = BladeVisualContact.FromBlade(
                new Vector3(0f, 0.35f, 1f), new Vector3(0f, 0.4f, 0f), new Vector3(0.1f, 0.1f, 0f),
                probe, probe.y, normal);
            Assert.AreEqual(0f, Vector3.Dot(contact.Point - probe, normal), 1e-5f);
            Assert.Less(contact.Drain.y, probe.y);
        }

        [TestCase(0.12f, -0.35f)]
        [TestCase(0.01f, 1.2f)]
        public void Droplets_ExpireAtWaterLevel(float height, float velocity)
        {
            const float g = 9.81f;
            float t = BladeVisualContact.FallTime(height, velocity, g);
            Assert.Greater(t, 0f);
            Assert.AreEqual(0f, height + velocity * t - 0.5f * g * t * t, 1e-5f);
        }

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
        public void Sea1SurfaceVisuals_RequireClearWaterAndActualSweep()
        {
            Sea1BladeContact visual = default;
            Assert.AreEqual(Sea1BladeContact.Marks.Entry,visual.Step(true,-.01f,.3f,.0f,.9f,20f,Dt));
            for(int i=0;i<72;i++)
            {
                // A stationary dipped blade can register drag from hull drift, but should not paint a new curl.
                Assert.AreEqual(Sea1BladeContact.Marks.None,visual.Step(true,-.08f,.5f,.012f,.9f,40f,Dt));
            }
            for(int i=0;i<15;i++)
            {
                Assert.AreEqual(Sea1BladeContact.Marks.None,visual.Step(false,.022f,0f,0f,0f,0f,Dt));
                Assert.AreEqual(Sea1BladeContact.Marks.None,visual.Step(true,-.009f,.1f,0f,.2f,3f,Dt));
            }
            int pulls = 0, lifts = 0;
            for(int i=0;i<36;i++)
            {
                if (visual.Step(true,-.06f,.52f,1.4f,1.1f,66f,Dt)==Sea1BladeContact.Marks.Pull) pulls++;
            }
            for(int i=0;i<15;i++)
            {
                if (visual.Step(false,.072f,0f,0f,0f,0f,Dt)==Sea1BladeContact.Marks.Lift) lifts++;
            }
            Assert.That(pulls,Is.InRange(2,3));
            Assert.AreEqual(1,lifts);
            Assert.AreEqual(Sea1BladeContact.Marks.Entry,visual.Step(true,-.016f,.17f,.45f,.6f,18f,Dt));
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
