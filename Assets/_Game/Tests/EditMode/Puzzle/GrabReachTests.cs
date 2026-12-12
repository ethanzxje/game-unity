using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>02-gameplay.md controls table (user 2026-12-12): reach from the palm point, radius 15 cm.</summary>
    public sealed class GrabReachTests
    {
        [Test]
        public void PalmPoint_OffsetIsInTheHandsFrame()
        {
            var hand = new Pose(new Vector3(1f, 1f, 1f), Quaternion.Euler(0f, 90f, 0f));
            Vector3 palm = GrabReach.PalmPoint(hand, new Vector3(0f, 0f, 0.05f));
            Assert.AreEqual(1.05f, palm.x, 1e-5f, "hand turned 90° about up: its forward is world +X");
            Assert.AreEqual(1f, palm.z, 1e-5f);
        }

        [Test]
        public void InReach_FourteenCm_True()
        {
            Assert.IsTrue(GrabReach.InReach(Vector3.zero, new Vector3(0f, 0.14f, 0f), 0.15f));
        }

        [Test]
        public void InReach_SixteenCm_False()
        {
            Assert.IsFalse(GrabReach.InReach(Vector3.zero, new Vector3(0.16f, 0f, 0f), 0.15f));
        }

        [Test]
        public void Accepts_EitherButtonObject_TakesGripAndTrigger()
        {
            Assert.IsTrue(GrabReach.Accepts(GrabButton.Either, GrabButton.Grip));
            Assert.IsTrue(GrabReach.Accepts(GrabButton.Either, GrabButton.Trigger));
            Assert.IsFalse(GrabReach.Accepts(GrabButton.Trigger, GrabButton.Grip));
        }

        [Test]
        public void StillHeld_EitherButtonObject_HeldWhileOneIsDown()
        {
            Assert.IsTrue(GrabReach.StillHeld(GrabButton.Either, false, true));
            Assert.IsFalse(GrabReach.StillHeld(GrabButton.Either, false, false));
            Assert.IsFalse(GrabReach.StillHeld(GrabButton.Grip, false, true));
        }

        [Test]
        public void Better_NearerSurface_Wins()
        {
            Assert.IsTrue(GrabReach.Better(0.001f, 0.04f, 0.004f, 0.001f));
        }

        [Test]
        public void Better_PalmInsideBoth_NearerCentreWins()
        {
            Assert.IsTrue(GrabReach.Better(0f, 0.0004f, 0f, 0.0025f));
            Assert.IsFalse(GrabReach.Better(0f, 0.0025f, 0f, 0.0004f));
        }
    }
}
