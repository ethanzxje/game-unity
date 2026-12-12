using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Geometry checks of the lamp puzzle (02-gameplay.md §5 parameter table).</summary>
    public sealed class PuzzleMathTests
    {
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
        public void RingFit_WithinOneAndHalfCmAndTenDegrees_Fits()
        {
            var slot = new Pose(Vector3.zero, Quaternion.identity);
            var ring = new Pose(new Vector3(0.01f, 0.005f, 0f), Quaternion.Euler(0f, 0f, 9f));
            RingFitResult r = RingFit.Evaluate(ring, slot, 0.015f, 10f);
            Assert.IsTrue(r.Fits);
            Assert.AreEqual(Mathf.Sqrt(0.0001f + 0.000025f), r.PositionError, 1e-5f);
            Assert.AreEqual(9f, r.AngleError, 1e-3f);
        }

        [Test]
        public void RingFit_NotchElevenDegreesOff_DoesNotFit()
        {
            var slot = new Pose(Vector3.zero, Quaternion.identity);
            var ring = new Pose(Vector3.zero, Quaternion.Euler(0f, 0f, 11f));
            Assert.IsFalse(RingFit.Evaluate(ring, slot, 0.015f, 10f).Fits);
        }

        [Test]
        public void RingFit_TiltedOutOfTheGroove_CountsInTheAngle()
        {
            var slot = new Pose(Vector3.zero, Quaternion.identity);
            var ring = new Pose(Vector3.zero, Quaternion.Euler(12f, 0f, 0f));
            Assert.IsFalse(RingFit.Evaluate(ring, slot, 0.015f, 10f).Fits);
        }

        [Test]
        public void RingFit_TwoCmAway_DoesNotFit()
        {
            var slot = new Pose(Vector3.zero, Quaternion.identity);
            var ring = new Pose(new Vector3(0f, 0.02f, 0f), Quaternion.identity);
            Assert.IsFalse(RingFit.Evaluate(ring, slot, 0.015f, 10f).Fits);
        }

        [Test]
        public void LensAim_AngleToSea_IgnoresPitch()
        {
            Vector3 beam = Quaternion.Euler(-20f, 8f, 0f) * Vector3.forward;
            Assert.AreEqual(8f, LensAim.AngleToSea(beam, Vector3.forward), 1e-3f);
        }

        [Test]
        public void StrikeDetector_FastAlongStriker_Strikes()
        {
            var s = new StrikeDetector(0.02f, 0.3f, 1f);
            Assert.IsTrue(s.Update(0.01f, 0.5f, 0.05f));
            Assert.IsTrue(s.SparkActive);
        }

        [Test]
        public void StrikeDetector_SlowOrFar_DoesNotStrike()
        {
            var s = new StrikeDetector(0.02f, 0.3f, 1f);
            Assert.IsFalse(s.Update(0.01f, 0.2f, 0.05f));
            Assert.IsFalse(s.Update(0.03f, 0.6f, 0.05f));
        }

        [Test]
        public void StrikeDetector_OneStrikePerPass_SparkDiesAfterOneSecond()
        {
            var s = new StrikeDetector(0.02f, 0.3f, 1f);
            Assert.IsTrue(s.Update(0.01f, 0.5f, 0.05f));
            Assert.IsFalse(s.Update(0.01f, 0.5f, 0.05f), "same pass along the striker");
            s.Update(0.05f, 0f, 0.5f);
            Assert.IsTrue(s.SparkActive);
            s.Update(0.05f, 0f, 0.5f);
            Assert.IsFalse(s.SparkActive, "spark dies after 1 s");
            Assert.IsTrue(s.Update(0.01f, 0.5f, 0.05f), "a new pass strikes again");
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
