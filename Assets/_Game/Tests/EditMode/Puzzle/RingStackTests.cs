using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// Lens panels on their sockets (02-gameplay.md §5 parameter table, user 2026-12-12): a held panel is taken when its
    /// centre is within 10 cm of ITS socket and its outward normal (+Z) within 40° of the socket's; slide 0.3 s.
    /// </summary>
    public sealed class RingStackTests
    {
        private static readonly RingCaptureZone Zone = new RingCaptureZone { Radius = 0.10f, MaxAngleDegrees = 40f };

        // A socket on the lens' front: outward normal +Z, 1.2 m above the floor, half a metre from the axis.
        private static readonly Vector3 Socket = new Vector3(0.2f, 1.2f, 0.5f);

        private static bool In(Vector3 centre, Vector3 normal) => RingStack.InCaptureZone(centre, normal, Socket, Vector3.forward, Zone);

        [Test]
        public void InCaptureZone_NineCmFromTheSocketNormalAligned_True()
        {
            Assert.IsTrue(In(Socket + new Vector3(0.09f, 0f, 0f), Vector3.forward));
        }

        [Test]
        public void InCaptureZone_ElevenCmFromTheSocket_False()
        {
            Assert.IsFalse(In(Socket + new Vector3(0f, 0.11f, 0f), Vector3.forward));
        }

        [Test]
        public void InCaptureZone_DistanceCountsInEveryDirection_False()
        {
            Assert.IsFalse(In(Socket + new Vector3(0f, 0f, 0.11f), Vector3.forward), "11 cm out along the normal");
            Assert.IsFalse(In(Socket + new Vector3(0.07f, 0.07f, 0.07f), Vector3.forward), "12 cm diagonal");
        }

        [Test]
        public void InCaptureZone_FivecmOutAlongTheNormal_True()
        {
            // The scenario seam SimulatePlaceRing releases a panel 5 cm out from its socket along +Z.
            Assert.IsTrue(In(Socket + Vector3.forward * 0.05f, Vector3.forward));
        }

        [Test]
        public void InCaptureZone_NormalTurnedThirtyNineDegrees_True()
        {
            Assert.IsTrue(In(Socket, Quaternion.Euler(0f, 39f, 0f) * Vector3.forward));
        }

        [Test]
        public void InCaptureZone_NormalTurnedFortyOneDegrees_False()
        {
            Assert.IsFalse(In(Socket, Quaternion.Euler(41f, 0f, 0f) * Vector3.forward));
        }

        [Test]
        public void InCaptureZone_PanelBackToFront_False()
        {
            // Unlike the old symmetric ring, a panel has an outside: facing inward never seats.
            Assert.IsFalse(In(Socket, Vector3.back));
        }

        [Test]
        public void InCaptureZone_SocketTurnedWithTheLens_UsesTheSocketsNormal()
        {
            Vector3 normal = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
            Assert.IsTrue(RingStack.InCaptureZone(Socket, normal, Socket, normal, Zone));
            Assert.IsFalse(RingStack.InCaptureZone(Socket, Vector3.forward, Socket, normal, Zone));
        }

        [Test]
        public void AngleDegrees_PerpendicularNormals_Ninety()
        {
            Assert.AreEqual(90f, RingStack.AngleDegrees(Vector3.right, Vector3.up), 1e-3f);
        }

        [Test]
        public void AngleDegrees_ZeroVector_Opposite()
        {
            Assert.AreEqual(180f, RingStack.AngleDegrees(Vector3.zero, Vector3.up), 1e-3f);
        }

        [Test]
        public void SlidePose_Halfway_IsBetweenAndEased()
        {
            var from = new Pose(new Vector3(0f, 1f, 0f), Quaternion.identity);
            var seat = new Pose(Vector3.zero, Quaternion.identity);
            Pose mid = RingStack.SlidePose(from, seat, 0.15f, 0.3f);
            Assert.AreEqual(0.5f, mid.position.y, 1e-4f);
            Pose early = RingStack.SlidePose(from, seat, 0.03f, 0.3f);
            Assert.Greater(early.position.y, 0.9f, "smooth start: under 10 % of the way after 10 % of the time");
        }

        [Test]
        public void SlidePose_AfterTheSlideTime_IsTheSeat()
        {
            var from = new Pose(new Vector3(0.1f, 0.4f, 0f), Quaternion.Euler(30f, 0f, 0f));
            var seat = new Pose(new Vector3(0f, 0.1f, 0f), Quaternion.identity);
            Pose p = RingStack.SlidePose(from, seat, 0.31f, 0.3f);
            Assert.AreEqual(seat.position, p.position);
            Assert.AreEqual(0f, Quaternion.Angle(seat.rotation, p.rotation), 1e-3f);
        }

        // Headset feedback 2026-12-12 ("when it is close, let it go in"): PuzzleTuning capture 15 cm, any facing (180°).
        private static readonly Vector3[] Centres =
        {
            new Vector3(0f, 1.2f, 0.75f), new Vector3(0.75f, 1.4f, 0f), new Vector3(-0.75f, 1.0f, 0f),
        };

        private static readonly Vector3[] Normals = { Vector3.forward, Vector3.right, Vector3.left };

        private static int Nearest(Vector3 panel, Vector3 normal, bool[] free, float radius = 0.15f, float angle = 180f)
        {
            return RingStack.NearestFreeSocket(panel, normal, Centres, Normals, free, Centres.Length, radius, angle);
        }

        [Test]
        public void NearestFreeSocket_AnyPanelNearAnyGap_TakesThatGap()
        {
            var free = new[] { true, true, true };
            Assert.AreEqual(1, Nearest(Centres[1] + new Vector3(0.1f, 0f, 0.05f), Vector3.up, free));
        }

        [Test]
        public void NearestFreeSocket_FlippedPanel_StillTaken()
        {
            var free = new[] { true, true, true };
            Assert.AreEqual(0, Nearest(Centres[0] + Vector3.forward * 0.05f, Vector3.back, free));
        }

        [Test]
        public void NearestFreeSocket_SixteenCmAway_None()
        {
            var free = new[] { true, true, true };
            Assert.AreEqual(-1, Nearest(Centres[0] + Vector3.up * 0.16f, Vector3.forward, free));
        }

        [Test]
        public void NearestFreeSocket_FilledGap_Skipped()
        {
            var free = new[] { false, true, true };
            Assert.AreEqual(-1, Nearest(Centres[0] + Vector3.forward * 0.02f, Vector3.forward, free));
        }

        [Test]
        public void NearestFreeSocket_TwoInRange_TheCloserWins()
        {
            var centres = new[] { new Vector3(0f, 1f, 0f), new Vector3(0.2f, 1f, 0f) };
            var normals = new[] { Vector3.forward, Vector3.forward };
            var free = new[] { true, true };
            Assert.AreEqual(1, RingStack.NearestFreeSocket(new Vector3(0.12f, 1f, 0f), Vector3.forward, centres, normals, free,
                2, 0.15f, 180f));
        }

        [Test]
        public void NearestFreeSocket_AngleLimit_StillApplies()
        {
            var free = new[] { true, true, true };
            Assert.AreEqual(-1, Nearest(Centres[0], Vector3.back, free, 0.15f, 40f));
        }
    }
}
