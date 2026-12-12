using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Shore.Tests
{
    /// <summary>02-gameplay.md 4b: the body never walks off a dock edge; drop ≤ 0.35 m is a step, more is a ledge;
    /// sliding along the edge is kept.</summary>
    public sealed class LedgeGuardTests
    {
        private const float MaxDrop = 0.35f;

        [Test]
        public void IsGround_NoHit_False()
        {
            Assert.IsFalse(LedgeGuard.IsGround(0.8f, false, 0f, MaxDrop));
        }

        [Test]
        public void IsGround_SameLevel_True()
        {
            Assert.IsTrue(LedgeGuard.IsGround(0.8f, true, 0.8f, MaxDrop));
        }

        [Test]
        public void IsGround_StepDownWithinLimit_True()
        {
            Assert.IsTrue(LedgeGuard.IsGround(0.8f, true, 0.46f, MaxDrop));
        }

        [Test]
        public void IsGround_DropBeyondLimit_False()
        {
            Assert.IsFalse(LedgeGuard.IsGround(0.8f, true, 0.44f, MaxDrop));
        }

        [Test]
        public void IsGround_HigherGround_True()
        {
            Assert.IsTrue(LedgeGuard.IsGround(0.8f, true, 1.0f, MaxDrop));
        }

        [Test]
        public void Filter_AllGround_KeepsMove()
        {
            Vector3 move = new Vector3(0.01f, 0f, 0.02f);
            Assert.AreEqual(move, LedgeGuard.Filter(move, true, true, true));
        }

        [Test]
        public void Filter_LedgeAheadButXSlides_KeepsOnlyX()
        {
            Vector3 move = new Vector3(0.01f, -0.03f, 0.02f);
            Vector3 f = LedgeGuard.Filter(move, false, true, false);
            Assert.AreEqual(new Vector3(0.01f, -0.03f, 0f), f, "vertical kept, Z (toward the ledge) removed");
        }

        [Test]
        public void Filter_LedgeAheadButZSlides_KeepsOnlyZ()
        {
            Vector3 move = new Vector3(0.01f, 0f, 0.02f);
            Assert.AreEqual(new Vector3(0f, 0f, 0.02f), LedgeGuard.Filter(move, false, false, true));
        }

        [Test]
        public void Filter_Corner_StopsHorizontal()
        {
            Vector3 move = new Vector3(0.01f, -0.02f, 0.02f);
            Assert.AreEqual(new Vector3(0f, -0.02f, 0f), LedgeGuard.Filter(move, false, false, false));
        }
    }
}
