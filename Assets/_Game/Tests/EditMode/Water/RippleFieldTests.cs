using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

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
        public void ReusedBladeSlot_ResetsItsShapeForAnOrdinaryRing()
        {
            var f = new RippleField(1);
            int slot = f.SpawnBlade(0f, 0f, 0f, 0.1f, 0.5f, 1.5f, 1f, 0, Vector2.up * 4f, 2f, 1f);
            Assert.AreEqual(Vector2.up, f.Axis(slot));
            Assert.AreEqual(new Vector2(2f, 1f), f.Profile(slot));
            f.Spawn(0f, 0f, 0.1f, 0.1f, 0.5f, 1.5f, 1f, 1);
            Assert.AreEqual(Vector2.right, f.Axis(slot));
            Assert.AreEqual(new Vector2(1f, 0f), f.Profile(slot));
            Assert.AreEqual(1, f.LiveCount);
        }

        [Test]
        public void RealTrace_AdvectsAndClearsItsSlotOnReuse()
        {
            var f = new RippleField(1);
            int s = f.SpawnTrace(1f,2f,0f,.15f,.28f,.65f,.5f,0,Vector2.right,1.66f,
                RippleField.TraceKind.Pull,new Vector2(1f,0f));
            Assert.AreEqual((float)RippleField.TraceKind.Pull,f.Profile(s).y);
            Assert.That(f.CenterAt(s,.5f).x,Is.InRange(1.18f,1.26f));
            f.Spawn(3f,4f,.6f,.1f,.45f,1f,.8f,1);
            Assert.AreEqual(Vector2.right,f.Axis(s));
            Assert.AreEqual(0f,f.Profile(s).y);
            Assert.AreEqual(new Vector2(3f,4f),f.CenterAt(s,1.1f));
            Assert.AreEqual(1,f.LiveCount);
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
