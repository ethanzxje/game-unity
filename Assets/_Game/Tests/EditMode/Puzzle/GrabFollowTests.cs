using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Held-object pose math (02-gameplay.md "Controls and interactions": grab, rotate, slide, turn).</summary>
    public sealed class GrabFollowTests
    {
        [Test]
        public void Free_KeepsOffsetInHand()
        {
            var hand = new Pose(new Vector3(1f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            var inHand = new Pose(new Vector3(0f, 0f, 0.1f), Quaternion.identity);
            Pose p = GrabFollow.Free(hand, inHand);
            Assert.AreEqual(1.1f, p.position.x, 1e-5f);
            Assert.AreEqual(0f, p.position.z, 1e-5f);
        }

        [Test]
        public void Swivel_FollowsHandRotationChange()
        {
            Quaternion q = GrabFollow.Swivel(Quaternion.identity, Quaternion.Euler(0f, 30f, 0f), Quaternion.Euler(10f, 0f, 0f));
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(10f, 0f, 0f), q), 1e-3f);
        }

        [Test]
        public void YawDelta_HandMovesAroundPivot()
        {
            float d = GrabFollow.YawDelta(Vector3.zero, new Vector3(0f, 1f, 1f), new Vector3(1f, 1f, 0f));
            Assert.AreEqual(90f, d, 1e-3f);
        }

        [Test]
        public void Slide_ClampsToTravel()
        {
            Assert.AreEqual(0.03f, GrabFollow.Slide(Vector3.forward, Vector3.zero, new Vector3(0f, 0.2f, 0.03f), 0f, 0.06f), 1e-5f);
            Assert.AreEqual(0.06f, GrabFollow.Slide(Vector3.forward, Vector3.zero, new Vector3(0f, 0f, 0.5f), 0f, 0.06f), 1e-5f);
            Assert.AreEqual(0f, GrabFollow.Slide(Vector3.forward, Vector3.zero, new Vector3(0f, 0f, -0.5f), 0.02f, 0.06f), 1e-5f);
        }

        [Test]
        public void Twist_OnlyRollAboutAxisCounts()
        {
            Quaternion now = Quaternion.AngleAxis(40f, Vector3.forward) * Quaternion.AngleAxis(20f, Vector3.up);
            float t = GrabFollow.Twist(Quaternion.identity, Quaternion.AngleAxis(40f, Vector3.forward), Vector3.forward);
            Assert.AreEqual(40f, t, 1e-3f);
            Assert.AreEqual(-30f, GrabFollow.Twist(Quaternion.identity, Quaternion.AngleAxis(-30f, Vector3.forward), Vector3.forward), 1e-3f);
            Assert.That(GrabFollow.Twist(Quaternion.identity, now, Vector3.forward), Is.InRange(35f, 45f));
        }
    }
}
