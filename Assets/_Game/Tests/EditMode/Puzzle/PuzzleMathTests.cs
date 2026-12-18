using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Geometry checks of the lamp puzzle (02-gameplay.md §5 parameter table).</summary>
    public sealed class PuzzleMathTests
    {
        [Test]
        public void StrikeDetector_SeparatedShortContactsDoNotAddUp()
        {
            var s = new StrikeDetector(.012f, .3f, 1f);
            Vector3 outside = new Vector3(0f, .013f, .01f);
            Assert.IsFalse(s.Sweep(Vector3.up * .008f, outside, .0365f, .026f, 1f / 72f));
            Assert.IsFalse(s.Sweep(outside, new Vector3(0f, .008f, .02f), .0365f, .026f, 1f / 72f));
        }

        [Test]
        public void Heat_ColdAtTheNearRadius_HotOnTheWick()
        {
            // 02-gameplay.md §5 step 3: the spot warms within 50 cm of the wick.
            Assert.AreEqual(0f, MirrorAim.Heat(0.5f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, MirrorAim.Heat(2f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, MirrorAim.Heat(float.PositiveInfinity, 0.5f), 1e-5f);
            Assert.AreEqual(0.5f, MirrorAim.Heat(0.25f, 0.5f), 1e-5f);
            Assert.AreEqual(1f, MirrorAim.Heat(0f, 0.5f), 1e-5f);
        }

        [Test]
        public void RoomExit_LevelRayFromInside_EndsOnTheWall()
        {
            // No collider in the way (window glass): the spot is drawn on the wall cylinder, not in mid-air.
            float t = MirrorAim.RoomExit(new Vector3(0.5f, 1.2f, 0f), Vector3.right, 2.16f, 0f, 3f);
            Assert.AreEqual(1.66f, t, 1e-4f);
        }

        [Test]
        public void RoomExit_SteepRays_EndOnTheFloorOrTheCeiling()
        {
            Vector3 down = new Vector3(0.1f, -1f, 0f).normalized;
            Vector3 up = new Vector3(0.1f, 1f, 0f).normalized;
            Vector3 origin = new Vector3(0f, 1f, 0f);
            Assert.AreEqual(0f, (origin + down * MirrorAim.RoomExit(origin, down, 2.16f, 0f, 3f)).y, 1e-4f);
            Assert.AreEqual(3f, (origin + up * MirrorAim.RoomExit(origin, up, 2.16f, 0f, 3f)).y, 1e-4f);
        }

        [Test]
        public void SpotDistance_MirrorFacingHalfway_HitsWick()
        {
            // Sun from +X (light travels −X), mirror at the origin, wick 1 m along −Z: the mirror normal halfway between
            // the reversed sun direction (+X) and the wick direction (−Z) reflects the light straight onto the wick.
            Vector3 sunTravel = Vector3.left;
            Vector3 wick = new Vector3(0f, 0f, -1f);
            Vector3 normal = (Vector3.right + Vector3.back).normalized;
            float d = MirrorAim.SpotDistance(Vector3.zero, normal, sunTravel, wick);
            Assert.AreEqual(0f, d, 1e-4f);
        }

        [Test]
        public void SpotDistance_MirrorTurnedTwoDegrees_MissesThreeCentimetres()
        {
            // 2° of mirror turn moves the reflected ray 4°: 1 m away that is ~7 cm, outside the 3 cm hit radius.
            Vector3 normal = Quaternion.Euler(0f, 2f, 0f) * (Vector3.right + Vector3.back).normalized;
            float d = MirrorAim.SpotDistance(Vector3.zero, normal, Vector3.left, new Vector3(0f, 0f, -1f));
            Assert.Greater(d, 0.03f);
            Assert.AreEqual(Mathf.Sin(4f * Mathf.Deg2Rad), d, 2e-3f);
        }

        [Test]
        public void SpotDistance_MirrorBackFacingSun_IsInfinite()
        {
            float d = MirrorAim.SpotDistance(Vector3.zero, Vector3.right, Vector3.right, new Vector3(0f, 0f, -1f));
            Assert.IsTrue(float.IsPositiveInfinity(d));
        }

        [Test]
        public void LensAim_AngleToSea_IgnoresPitch()
        {
            Vector3 beam = Quaternion.Euler(-20f, 8f, 0f) * Vector3.forward;
            Assert.AreEqual(8f, LensAim.AngleToSea(beam, Vector3.forward), 1e-3f);
        }

        [TestCase(.01f, 1f)]
        [TestCase(-.0465f, -1f)]
        public void StrikeDetector_CrossesWholeSideBetweenFrames_OncePerPass(float y, float direction)
        {
            var s = new StrikeDetector(.012f, .3f, 1f);
            var a = new Vector3(0f, y, -.04f * direction);
            var b = new Vector3(0f, y, .04f * direction);
            Assert.IsTrue(s.Sweep(a, b, .0365f, .026f, .025f));
            Assert.IsTrue(s.SparkActive);
            Assert.IsFalse(s.Sweep(b, a, .0365f, .026f, .025f));
            s.Sweep(a, a, .0365f, .026f, 1f);
            Assert.IsFalse(s.SparkActive);
            Assert.IsTrue(s.Sweep(a, b, .0365f, .026f, .025f));
            s.Reset();
            Assert.IsFalse(s.SparkActive);
        }

        [Test]
        public void StrikeDetector_SlowFarPerpendicularAndJitterDoNotStrike()
        {
            var s = new StrikeDetector(.012f, .3f, 1f);
            var end = Vector3.forward * .02f;
            Assert.IsFalse(s.Sweep(Vector3.zero, end, .0365f, .026f, .1f));
            Assert.IsFalse(s.Sweep(Vector3.up * .03f, end + Vector3.up * .03f, .0365f, .026f, .02f));
            Assert.IsFalse(s.Sweep(Vector3.up * .05f, end, .0365f, .026f, .02f));
            Assert.IsFalse(s.Sweep(Vector3.zero, end * .3f, .0365f, .026f, .01f));
            Assert.IsFalse(s.Sweep(end * .3f, Vector3.zero, .0365f, .026f, .01f));
        }

        [Test]
        public void StrikeDetector_AccumulatesContactAt72Hz()
        {
            var s = new StrikeDetector(.012f, .3f, 1f);
            var delta = Vector3.forward * .005f;
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(i == 2, s.Sweep(delta * i, delta * (i + 1), .0365f, .026f, 1f / 72f));
        }

        [Test]
        public void ReturnToPlace_OutOfReachThreeSeconds_Returns()
        {
            var r = new ReturnToPlace(3f);
            Assert.IsFalse(r.Update(false, true, 2.9f));
            Assert.IsTrue(r.Update(false, true, 0.2f));
        }

        [Test]
        public void ReturnToPlace_HeldOrBackInReach_ResetsTimer()
        {
            var r = new ReturnToPlace(3f);
            r.Update(false, true, 2f);
            r.Update(true, true, 0.1f);
            Assert.IsFalse(r.Update(false, true, 2f));
            r.Update(false, false, 0.1f);
            Assert.IsFalse(r.Update(false, true, 2f));
        }

        [Test]
        public void TrayLogic_SlidesToFullTravel_Opens()
        {
            var t = new TraySlide(0.06f, 0.95f);
            t.SetOffset(0.03f);
            Assert.IsFalse(t.IsOpen);
            t.SetOffset(0.058f);
            Assert.IsTrue(t.IsOpen);
            t.SetOffset(0.2f);
            Assert.AreEqual(0.06f, t.Offset, 1e-6f);
        }
    }
}
