using System;
using MyVrGame.LampRoom;
using NUnit.Framework;

namespace MyVrGame.LampRoom.Tests
{
    // 03-content.md: the light ramps up over >= 2 s; no intensity change faster than 3 Hz.
    public sealed class BeaconRampTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void RampShorterThan2s_IsRaisedTo2s()
        {
            Assert.AreEqual(2f, new BeaconRamp(0.5f).RampSeconds, Eps);
            Assert.AreEqual(3f, new BeaconRamp(3f).RampSeconds, Eps);
        }

        [Test]
        public void LightUp_TakesRampSeconds_Monotonic()
        {
            var ramp = new BeaconRamp(2f);
            ramp.SetLit(true);
            float last = 0f;
            float t = 0f;
            while (ramp.Level < 1f)
            {
                ramp.Step(1f / 72f);
                t += 1f / 72f;
                Assert.GreaterOrEqual(ramp.Level, last, "a single rising ramp, never a flicker");
                last = ramp.Level;
                Assert.Less(t, 3f, "ramp must finish");
            }
            Assert.GreaterOrEqual(t, 2f - 1f / 72f, "full level no sooner than 2 s");
            Assert.IsTrue(ramp.IsSettled);
        }

        [Test]
        public void HitchFrame_CannotJumpToFull()
        {
            var ramp = new BeaconRamp(2f);
            ramp.SetLit(true);
            ramp.Step(0.5f);
            Assert.AreEqual(0.25f, ramp.Level, Eps);
        }

        [Test]
        public void StartLit_IsFullAndSettled_SetDark_RampsDown()
        {
            var ramp = new BeaconRamp(2f, startLit: true);
            Assert.AreEqual(1f, ramp.Level, Eps);
            Assert.IsTrue(ramp.IsSettled);
            ramp.SetLit(false);
            ramp.Step(1f);
            Assert.AreEqual(0.5f, ramp.Level, Eps);
            ramp.Step(5f);
            Assert.AreEqual(0f, ramp.Level, Eps);
        }

        [Test]
        public void Step_DoesNotAllocate()
        {
            var ramp = new BeaconRamp();
            ramp.SetLit(true);
            ramp.Step(0.01f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                ramp.Step(1f / 72f);
            }
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
