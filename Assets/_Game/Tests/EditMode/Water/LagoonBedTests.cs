using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water: Color": depth = level - bed; RowingPool bed: deep 4 m in the middle, shallows 0.4 m in a
    // 10 m ring along the edges (RowingPoolLayout). Foam band 0.2-0.5 m from the shore (shore distance).
    public sealed class LagoonBedTests
    {
        private static LagoonBed Pool()
        {
            // RowingPoolLayout: level 0, half size 50, deep 4, shallow 0.4, ring 10; bank 3 m wide to +1.2 m; wall footprint.
            return new LagoonBed(0f, 50f, 4f, 0.4f, 10f, 3f, 1.2f, new[] { new Vector4(25f, -30f, 33f, -14f) });
        }

        [Test]
        public void DepthAt_OpenLagoon_IsFourMeters()
        {
            Assert.AreEqual(4f, Pool().DepthAt(0f, 0f), 1e-5f);
            Assert.AreEqual(4f, Pool().DepthAt(-30f, 20f), 1e-5f);
        }

        [Test]
        public void DepthAt_ShallowsRing_SlopesFromFourToPointFourMeters()
        {
            LagoonBed b = Pool();
            Assert.AreEqual(4f, b.DepthAt(40f, 0f), 1e-4f, "ring starts 10 m from the edge");
            Assert.AreEqual(0.4f, b.DepthAt(50f, 0f), 1e-4f, "0.4 m at the edge");
            float prev = 5f;
            for (float x = 40f; x <= 50f; x += 0.5f)
            {
                float d = b.DepthAt(x, 0f);
                Assert.Less(d, prev + 1e-6f, "depth only decreases towards the edge");
                prev = d;
            }
        }

        [Test]
        public void HeightAt_BankBeyondTheEdge_RisesAboveTheWaterLevel()
        {
            LagoonBed b = Pool();
            Assert.Less(b.HeightAt(50f, 0f), 0f);
            Assert.Greater(b.HeightAt(54f, 0f), 1f);
            Assert.AreEqual(0f, b.DepthAt(54f, 0f), 1e-6f);
        }

        [Test]
        public void ShoreDistanceAt_BandStartsAtTheWaterline()
        {
            LagoonBed b = Pool();
            float shoreX = 50f + b.ShoreOffset;
            Assert.AreEqual(0f, b.ShoreDistanceAt(shoreX + 0.1f, 0f), 1e-6f, "on land");
            Assert.AreEqual(0.3f, b.ShoreDistanceAt(shoreX - 0.3f, 0f), 1e-3f);
            Assert.AreEqual(0.5f, b.ShoreDistanceAt(0f, shoreX - 0.5f), 1e-3f);
        }

        [Test]
        public void ShoreDistanceAt_RockWall_IsMeasuredFromItsFootprint()
        {
            LagoonBed b = Pool();
            Assert.AreEqual(0f, b.ShoreDistanceAt(28f, -20f), 1e-6f, "inside the footprint");
            Assert.AreEqual(0.4f, b.ShoreDistanceAt(24.6f, -20f), 1e-4f, "0.4 m from the wall face");
            Assert.AreEqual(1f, b.ShoreDistanceAt(24f, -20f), 1e-4f);
        }

        [Test]
        public void RubbleShelf_RisesToShallowDepthAtTheWallFace()
        {
            var b = new LagoonBed(0f, 50f, 4f, 0.4f, 10f, 3f, 1.2f, new[] { new Vector4(25f, -30f, 33f, -14f) }, 1.5f, 0.4f);
            Assert.AreEqual(4f, b.DepthAt(23f, -20f), 1e-4f, "open water beyond the shelf");
            Assert.AreEqual(0.4f, b.DepthAt(24.999f, -20f), 0.01f, "0.4 m deep at the face");
            Assert.Greater(b.DepthAt(24.2f, -20f), 0.4f);
            Assert.Less(b.DepthAt(24.2f, -20f), 4f);
            Assert.Less(b.ShoreDistanceAt(24.8f, -20f), 0.5f, "foam band reaches the wall");
        }
    }
}
