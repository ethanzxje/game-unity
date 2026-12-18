using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Shore.Tests
{
    /// <summary>02-gameplay.md 4b: step ashore at bow ≤ 1.5 m and boat ≤ 0.8 m/s; back in within 2.0 m of the seat;
    /// hysteresis +0.2 m / +0.1 m/s so the haptic tick does not repeat at the threshold.</summary>
    public sealed class ShoreRulesTests
    {
        private const float Tol = 1e-4f;

        [Test]
        public void CanStepAshore_CloseAndSlow_True()
        {
            Assert.IsTrue(ShoreRules.CanStepAshore(1.5f, 0.8f, false));
        }

        [Test]
        public void CanStepAshore_TooFar_False()
        {
            Assert.IsFalse(ShoreRules.CanStepAshore(1.51f, 0.2f, false));
        }

        [Test]
        public void CanStepAshore_TooFast_False()
        {
            Assert.IsFalse(ShoreRules.CanStepAshore(0.5f, 0.81f, false));
        }

        [Test]
        public void CanStepAshore_AlreadyOfferedWithinHysteresis_StaysTrue()
        {
            Assert.IsTrue(ShoreRules.CanStepAshore(1.69f, 0.89f, true));
        }

        [Test]
        public void CanStepAshore_AlreadyOfferedBeyondHysteresis_False()
        {
            Assert.IsFalse(ShoreRules.CanStepAshore(1.71f, 0.5f, true));
            Assert.IsFalse(ShoreRules.CanStepAshore(1.0f, 0.91f, true));
        }

        [Test]
        public void CanStepAshore_NaN_False()
        {
            Assert.IsFalse(ShoreRules.CanStepAshore(float.NaN, 0f, true));
            Assert.IsFalse(ShoreRules.CanStepAshore(0f, float.NaN, true));
        }

        [Test]
        public void CanStepIn_WithinReach_True()
        {
            Assert.IsTrue(ShoreRules.CanStepIn(2.0f, false));
        }

        [Test]
        public void CanStepIn_BeyondReach_False()
        {
            Assert.IsFalse(ShoreRules.CanStepIn(2.01f, false));
        }

        [Test]
        public void CanStepIn_OfferedWithinHysteresis_StaysTrue()
        {
            Assert.IsTrue(ShoreRules.CanStepIn(2.19f, true));
            Assert.IsFalse(ShoreRules.CanStepIn(2.21f, true));
        }

        [Test]
        public void HorizontalDistanceToBox_InsideFootprint_Zero()
        {
            float d = ShoreRules.HorizontalDistanceToBox(new Vector3(0.3f, 5f, -0.2f), Vector3.zero, Quaternion.identity,
                new Vector3(1f, 0.5f, 1f));
            Assert.AreEqual(0f, d, Tol, "height ignored");
        }

        [Test]
        public void HorizontalDistanceToBox_OffTheEnd_DistanceToFace()
        {
            float d = ShoreRules.HorizontalDistanceToBox(new Vector3(0f, 0f, 2.5f), Vector3.zero, Quaternion.identity,
                new Vector3(1f, 0.5f, 1f));
            Assert.AreEqual(1.5f, d, Tol);
        }

        [Test]
        public void HorizontalDistanceToBox_RotatedBox_UsesItsFrame()
        {
            // Box 4 m long along its local Z, turned 90°: its long axis lies along world X.
            Quaternion r = Quaternion.Euler(0f, 90f, 0f);
            float d = ShoreRules.HorizontalDistanceToBox(new Vector3(1.9f, 0f, 0f), Vector3.zero, r, new Vector3(0.5f, 0.5f, 2f));
            Assert.AreEqual(0f, d, Tol);
            d = ShoreRules.HorizontalDistanceToBox(new Vector3(0f, 0f, 1.5f), Vector3.zero, r, new Vector3(0.5f, 0.5f, 2f));
            Assert.AreEqual(1f, d, Tol);
        }

        [Test]
        public void FreezesWalking_DuringWatchOnlySequences()
        {
            // The lamp room (floor included) is hidden during the 360° memory: a walking body would fall (15-video-360.md).
            Assert.IsTrue(ShoreRules.FreezesWalking((int)MyVrGame.Core.Flow.ChapterState.Intro));
            Assert.IsTrue(ShoreRules.FreezesWalking((int)MyVrGame.Core.Flow.ChapterState.Memory));
            Assert.IsFalse(ShoreRules.FreezesWalking((int)MyVrGame.Core.Flow.ChapterState.Puzzle));
            Assert.IsFalse(ShoreRules.FreezesWalking((int)MyVrGame.Core.Flow.ChapterState.FindKeepsake));
            Assert.IsFalse(ShoreRules.FreezesWalking((int)MyVrGame.Core.Flow.ChapterState.Ending));
        }

        [Test]
        public void HorizontalDistance_IgnoresHeight()
        {
            Assert.AreEqual(5f, ShoreRules.HorizontalDistance(new Vector3(0f, 10f, 0f), new Vector3(3f, -2f, 4f)), Tol);
        }
    }
}
