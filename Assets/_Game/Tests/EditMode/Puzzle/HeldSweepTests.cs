using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Box against two planes, with a model pivot 1 cm below the box centre.</summary>
    public sealed class HeldSweepTests : ISurfaceSweep
    {
        private const float Bottom = 0.02f;
        private const float Wall = 0.5f - 0.04f;
        private static readonly Vector3 Offset = new Vector3(0f, 0.01f, 0f);
        private static readonly Vector3 Start = new Vector3(0f, 0.2f, 0f);

        public bool Sweep(Vector3 origin, Vector3 direction, float distance, out float hitDistance, out Vector3 normal)
        {
            float floor = direction.y < 0f ? (Bottom - origin.y) / direction.y : float.PositiveInfinity;
            float wall = direction.x > 0f ? (Wall - origin.x) / direction.x : float.PositiveInfinity;
            hitDistance = Mathf.Min(floor, wall);
            normal = floor < wall ? Vector3.up : Vector3.left;
            return hitDistance >= 0f && hitDistance <= distance;
        }

        [Test]
        public void DeepHand_NeverSinksEvenAfterRepeatedPressure()
        {
            Vector3 p = Start;
            for (int i = 0; i < 120; i++)
            {
                p = HeldSweep.Move(p, Vector3.down * 2f, Offset, this);
                Assert.AreEqual(Bottom + HeldSweep.Skin, p.y + Offset.y, 1e-5f);
            }
        }

        [Test]
        public void Drag_SlidesAlongTop()
        {
            var target = new Vector3(0.3f, -0.8f, 0.15f);
            Vector3 p = HeldSweep.Move(Start, target, Offset, this);
            Assert.AreEqual(target.x, p.x, 1e-5f);
            Assert.AreEqual(target.z, p.z, 1e-5f);
            Assert.GreaterOrEqual(p.y + Offset.y, Bottom);
        }

        [Test]
        public void Corner_CanSlideAlongCreaseAndLiftOut()
        {
            Vector3 p = HeldSweep.Move(Start, new Vector3(1f, -1f, 0.2f), Offset, this);
            Assert.AreEqual(Wall - HeldSweep.Skin, p.x, 1e-5f);
            Assert.AreEqual(Bottom + HeldSweep.Skin, p.y + Offset.y, 1e-5f);
            Assert.AreEqual(0.2f, p.z, 1e-5f);
            Assert.Less(Vector3.Distance(Start, HeldSweep.Move(p, Start, Offset, this)), 1e-5f);
        }

        [Test]
        public void RepeatedSweep_IntoCrease_AllocatesNothing()
        {
            var target = new Vector3(1f, -1f, 0.2f);
            HeldSweep.Move(Start, target, Offset, this);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                HeldSweep.Move(Start, target, Offset, this);
            }
            Assert.AreEqual(0L, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Test]
        public void OnlySupportedTableDropsStay()
        {
            Vector3 top = LampRoomLayout.RepairTable + 0.02f * Vector3.up;
            Assert.IsTrue(HeldSweep.OnTable(top, top.y + HeldSweep.Skin));
            Assert.IsTrue(HeldSweep.OnTable(LampRoomLayout.LensTable, top.y));
            Assert.IsTrue(HeldSweep.OnTable(LampRoomLayout.DisplayTable, LampRoomLayout.DisplayTable.y));
            Assert.IsFalse(HeldSweep.OnTable(top, top.y + 0.02f));
            Assert.IsFalse(HeldSweep.OnTable(Vector3.zero, top.y));
            Assert.IsFalse(HeldSweep.OnTable(top, 0f));
        }
    }
}
