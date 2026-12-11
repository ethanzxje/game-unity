using MyVrGame.Water;
using NUnit.Framework;

namespace MyVrGame.Water.Tests
{
    public sealed class RippleFieldTests
    {
        [Test]
        public void Full_ReplacesOldest_NeverExceedsCapacity()
        {
            var f = new RippleField(3);
            for (int i = 0; i < 5; i++)
            {
                f.Spawn(i, 0f, i * 0.1f, 0.1f, 0.5f, 1.5f, 1f, i);
            }
            Assert.AreEqual(3, f.LiveCount);
            Assert.AreEqual(5, f.SpawnCount);
            float minX = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                minX = System.Math.Min(minX, f.Center(i).x);
            }
            Assert.AreEqual(2f, minX, "the two oldest were replaced");
        }

        [Test]
        public void Ripple_GrowsAndRetiresAfterItsLife()
        {
            var f = new RippleField(4);
            int s = f.Spawn(0f, 0f, 10f, 0.2f, 0.5f, 1.5f, 1f, 7);
            Assert.AreEqual(7, f.LastSpawnFrame);
            Assert.AreEqual(0.7f, f.Radius(s, 11f), 1e-5f);
            Assert.AreEqual(0.5f, f.Age01(s, 10.75f), 1e-5f);
            f.Tick(11.4f);
            Assert.AreEqual(1, f.LiveCount);
            f.Tick(11.5f);
            Assert.AreEqual(0, f.LiveCount, "ripples fade in 1.5 s (04-art-direction.md)");
        }

        [Test]
        public void SpawnAndTick_AllocateNothing()
        {
            var f = new RippleField(64);
            f.Spawn(0f, 0f, 0f, 0.1f, 0.5f, 1.5f, 1f, 0);
            f.Tick(0f);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                f.Spawn(i, i, i * 0.01f, 0.1f, 0.5f, 1.5f, 1f, i);
                f.Tick(i * 0.01f);
            }
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
