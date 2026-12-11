using MyVrGame.Controls;
using NUnit.Framework;

namespace MyVrGame.Controls.Tests
{
    // Feedback matrix, 02-gameplay.md: bite pulses (0.4-0.8 amp, 40 ms) on top of continuous drag (0.1-0.4 amp).
    public sealed class HapticSchedulerTests
    {
        [Test]
        public void Request_WithinDuration_OutputsAmplitude()
        {
            var s = new HapticScheduler();
            s.Request(Hand.Left, 0.6f, 0.04f, 10f);
            Assert.AreEqual(0.6f, s.AmplitudeAt(Hand.Left, 10.02f), 1e-5f);
            Assert.AreEqual(0f, s.AmplitudeAt(Hand.Right, 10.02f), 1e-5f);
        }

        [Test]
        public void Request_AfterDuration_OutputsZero()
        {
            var s = new HapticScheduler();
            s.Request(Hand.Right, 0.6f, 0.04f, 10f);
            Assert.AreEqual(0f, s.AmplitudeAt(Hand.Right, 10.05f), 1e-5f);
        }

        [Test]
        public void WeakerRequest_DuringStrongPulse_DoesNotReplaceIt()
        {
            var s = new HapticScheduler();
            s.Request(Hand.Left, 0.8f, 0.04f, 0f);
            s.Request(Hand.Left, 0.2f, 0.5f, 0.01f);
            Assert.AreEqual(0.8f, s.AmplitudeAt(Hand.Left, 0.02f), 1e-5f);
        }

        [Test]
        public void WeakerRequest_AfterStrongPulseEnded_Applies()
        {
            var s = new HapticScheduler();
            s.Request(Hand.Left, 0.8f, 0.04f, 0f);
            s.Request(Hand.Left, 0.2f, 0.5f, 0.05f);
            Assert.AreEqual(0.2f, s.AmplitudeAt(Hand.Left, 0.06f), 1e-5f);
        }

        [Test]
        public void Request_AmplitudeAboveOne_IsClamped()
        {
            var s = new HapticScheduler();
            s.Request(Hand.Left, 3f, 1f, 0f);
            Assert.AreEqual(1f, s.AmplitudeAt(Hand.Left, 0.5f), 1e-5f);
        }

        [Test]
        public void Clear_StopsEverything()
        {
            var s = new HapticScheduler();
            s.Request(Hand.Left, 0.5f, 1f, 0f);
            s.Request(Hand.Right, 0.5f, 1f, 0f);
            s.Clear();
            Assert.AreEqual(0f, s.AmplitudeAt(Hand.Left, 0.1f), 1e-5f);
            Assert.AreEqual(0f, s.AmplitudeAt(Hand.Right, 0.1f), 1e-5f);
        }
    }

    public sealed class GripLatchTests
    {
        [Test]
        public void Update_AbovePress_Holds()
        {
            var g = new GripLatch();
            Assert.IsTrue(g.Update(0.6f));
        }

        [Test]
        public void Update_BetweenThresholds_KeepsPreviousState()
        {
            var g = new GripLatch();
            Assert.IsFalse(g.Update(0.45f));
            g.Update(0.9f);
            Assert.IsTrue(g.Update(0.45f));
        }

        [Test]
        public void Update_BelowRelease_Releases()
        {
            var g = new GripLatch();
            g.Update(0.9f);
            Assert.IsFalse(g.Update(0.3f));
        }
    }
}
