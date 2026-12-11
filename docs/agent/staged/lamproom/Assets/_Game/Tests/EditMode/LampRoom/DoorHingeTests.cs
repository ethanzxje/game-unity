using System;
using MyVrGame.LampRoom;
using NUnit.Framework;

namespace MyVrGame.LampRoom.Tests
{
    public sealed class DoorHingeTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void Defaults_ClosedAtZero_OpenAngleMinus100_120DegPerSecond()
        {
            var door = new DoorHinge();
            Assert.AreEqual(0f, door.Angle, Eps);
            Assert.AreEqual(-100f, door.OpenAngle, Eps);
            Assert.AreEqual(120f, door.MaxDegreesPerSecond, Eps);
            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(door.IsMoving);
        }

        [Test]
        public void Open_MovesAtMaxSpeed_StopsAtTarget()
        {
            var door = new DoorHinge(-100f, 120f);
            door.Open();
            Assert.IsTrue(door.IsMoving);
            door.Step(0.5f);
            Assert.AreEqual(-60f, door.Angle, Eps, "never faster than 120 deg/s");
            door.Step(1f);
            Assert.AreEqual(-100f, door.Angle, Eps, "no overshoot");
            Assert.IsFalse(door.IsMoving);
        }

        [Test]
        public void Close_ReturnsToZero()
        {
            var door = new DoorHinge(90f, 90f, startOpen: true);
            Assert.AreEqual(90f, door.Angle, Eps);
            door.Close();
            door.Step(0.5f);
            Assert.AreEqual(45f, door.Angle, Eps);
            door.Step(10f);
            Assert.AreEqual(0f, door.Angle, Eps);
        }

        [Test]
        public void Toggle_MidSwing_ReversesFromCurrentAngle()
        {
            var door = new DoorHinge(-100f, 100f);
            door.Toggle();
            door.Step(0.3f);
            Assert.AreEqual(-30f, door.Angle, Eps);
            door.Toggle();
            Assert.IsFalse(door.IsOpen);
            door.Step(0.1f);
            Assert.AreEqual(-20f, door.Angle, Eps);
        }

        [Test]
        public void OpenAngle_IsClampedTo180_SpeedZeroIsInstant()
        {
            Assert.AreEqual(180f, new DoorHinge(270f).OpenAngle, Eps);
            Assert.AreEqual(-180f, new DoorHinge(-500f).OpenAngle, Eps);
            var door = new DoorHinge(-100f, 0f);
            door.Open();
            door.Step(0f);
            Assert.AreEqual(-100f, door.Angle, Eps);
        }

        [Test]
        public void Step_DoesNotAllocate()
        {
            var door = new DoorHinge();
            door.Step(0.01f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                if (i % 100 == 0)
                {
                    door.Toggle();
                }
                door.Step(1f / 72f);
            }
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
