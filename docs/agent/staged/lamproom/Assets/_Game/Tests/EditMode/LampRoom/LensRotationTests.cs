using System;
using MyVrGame.LampRoom;
using NUnit.Framework;

namespace MyVrGame.LampRoom.Tests
{
    // 03-content.md staging rules: a rotating beam turns <= 10 deg/s. Vendor default 8 deg/s, crank ratio 12.
    public sealed class LensRotationTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void Defaults_8DegPerSecond_Crank12_Stopped()
        {
            var lens = new LensRotation();
            Assert.AreEqual(8f, lens.DegreesPerSecond, Eps);
            Assert.AreEqual(12f, lens.CrankRatio, Eps);
            Assert.IsFalse(lens.Spinning);
            Assert.AreEqual(0f, lens.Step(1f), Eps, "a stopped lens does not turn");
        }

        [Test]
        public void Speed_IsCappedAtComfortLimit()
        {
            Assert.AreEqual(LensRotation.MaxDegreesPerSecond, new LensRotation(25f).DegreesPerSecond, Eps);
            Assert.AreEqual(10f, LensRotation.MaxDegreesPerSecond, Eps);
            Assert.AreEqual(0f, new LensRotation(-3f).DegreesPerSecond, Eps);
        }

        [Test]
        public void Spinning_NoEase_TurnsAtFullSpeed_CrankFollowsWithRatio()
        {
            var lens = new LensRotation(8f, 0f, 12f, spinning: true);
            for (int i = 0; i < 72; i++)
            {
                lens.Step(1f / 72f);
            }
            Assert.AreEqual(8f, lens.Angle, Eps);
            Assert.AreEqual(96f, lens.CrankAngle, 0.01f);
        }

        [Test]
        public void StartWithEase_ReachesFullSpeedAfterEaseTime_ExactDistance()
        {
            var lens = new LensRotation(8f, 2f);
            lens.StartSpinning();
            lens.Step(1f);
            Assert.AreEqual(4f, lens.Speed, Eps, "half speed half-way through the ease");
            Assert.AreEqual(2f, lens.Angle, Eps);
            lens.Step(1f);
            Assert.AreEqual(8f, lens.Speed, Eps);
            Assert.AreEqual(8f, lens.Angle, Eps, "0 -> 8 deg/s over 2 s covers 8 deg");
            lens.Step(1f);
            Assert.AreEqual(16f, lens.Angle, Eps);
        }

        [Test]
        public void StepPastEaseEnd_SplitsRampAndCruise()
        {
            var lens = new LensRotation(8f, 1f);
            lens.StartSpinning();
            lens.Step(2f);
            Assert.AreEqual(8f, lens.Speed, Eps);
            Assert.AreEqual(4f + 8f, lens.Angle, Eps, "1 s ramp (4 deg) + 1 s cruise (8 deg)");
        }

        [Test]
        public void StopWithEase_SlowsToRest_ThenInactive()
        {
            var lens = new LensRotation(8f, 2f, spinning: true);
            lens.StopSpinning();
            lens.Step(1f);
            Assert.AreEqual(4f, lens.Speed, Eps);
            lens.Step(5f);
            Assert.AreEqual(0f, lens.Speed, Eps);
            Assert.IsFalse(lens.IsActive);
            Assert.AreEqual(6f + 2f, lens.Angle, Eps, "8->4 over 1 s (6 deg) + 4->0 over 1 s (2 deg)");
        }

        [Test]
        public void SetSpinningImmediate_SkipsEase()
        {
            var lens = new LensRotation(8f, 3f);
            lens.SetSpinning(true, immediate: true);
            Assert.AreEqual(8f, lens.Speed, Eps);
            lens.SetSpinning(false, immediate: true);
            Assert.AreEqual(0f, lens.Speed, Eps);
        }

        [Test]
        public void Angles_StayWrappedIn0To360_OverLongSessions()
        {
            var lens = new LensRotation(10f, 0f, 12f, spinning: true);
            for (int i = 0; i < 72 * 3600; i++)
            {
                lens.Step(1f / 72f);
            }
            Assert.GreaterOrEqual(lens.Angle, 0f);
            Assert.Less(lens.Angle, 360f);
            Assert.GreaterOrEqual(lens.CrankAngle, 0f);
            Assert.Less(lens.CrankAngle, 360f);
        }

        [Test]
        public void ZeroOrNegativeDelta_DoesNothing()
        {
            var lens = new LensRotation(8f, 0f, 12f, spinning: true);
            Assert.AreEqual(0f, lens.Step(0f), Eps);
            Assert.AreEqual(0f, lens.Step(-1f), Eps);
            Assert.AreEqual(0f, lens.Angle, Eps);
        }

        [Test]
        public void Step_DoesNotAllocate()
        {
            var lens = new LensRotation(8f, 1.5f, 12f, spinning: true);
            lens.Step(1f / 72f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                if (i == 500)
                {
                    lens.StopSpinning();
                }
                lens.Step(1f / 72f);
            }
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
