using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// The three nested lens pieces L, M, S on their own slots (02-gameplay.md §5 parameter table, lamp room v4; user
    /// 2026-12-12: any order, any facing, 15 cm, preview 30 cm, slide 0.3 s). The three slots share the hole centre, so a
    /// piece is only ever compared with the slot of its own index.
    /// </summary>
    public sealed class RingStackTests
    {
        private const float Capture = 0.15f;
        private const float Preview = 0.30f;

        // The hole centre on the lens surface: 0.72 m from the axis, 1.86 m up; the slots' axis faces the door (+Z here).
        private static readonly Vector3 Hole = new Vector3(0f, 1.86f, 0.72f);

        private static RingProximity Near(Vector3 piece, Vector3 axis, float angle = 180f)
        {
            return RingStack.Proximity(piece, axis, Hole, Vector3.forward, Capture, Preview, angle);
        }

        [Test]
        public void Proximity_FourteenCmFromItsSlot_Capture()
        {
            Assert.AreEqual(RingProximity.Capture, Near(Hole + new Vector3(0.14f, 0f, 0f), Vector3.forward));
        }

        [Test]
        public void Proximity_SixteenCmFromItsSlot_PreviewNotCapture()
        {
            Assert.AreEqual(RingProximity.Preview, Near(Hole + new Vector3(0f, 0.16f, 0f), Vector3.forward));
        }

        [Test]
        public void Proximity_DistanceCountsInEveryDirection()
        {
            Assert.AreEqual(RingProximity.Preview, Near(Hole + new Vector3(0f, 0f, 0.16f), Vector3.forward), "16 cm out along the axis");
            Assert.AreEqual(RingProximity.Preview, Near(Hole + new Vector3(0.1f, 0.1f, 0.1f), Vector3.forward), "17 cm diagonal");
        }

        [Test]
        public void Proximity_FiveCmFromItsSlot_Capture()
        {
            // The scenario seam SimulatePlaceRing releases a piece 5 cm from its slot.
            Assert.AreEqual(RingProximity.Capture, Near(Hole + Vector3.up * 0.05f, Vector3.forward));
        }

        [Test]
        public void Proximity_ThirtyOneCmAway_Far()
        {
            Assert.AreEqual(RingProximity.Far, Near(Hole + Vector3.down * 0.31f, Vector3.forward));
            Assert.AreEqual(RingProximity.Preview, Near(Hole + Vector3.down * 0.29f, Vector3.forward), "just inside the ghost radius");
        }

        [Test]
        public void Proximity_AnyFacingAt180Degrees_StillCapture()
        {
            // User 2026-12-12: any facing. A flipped piece and a sideways one both go in; the slide turns them.
            Assert.AreEqual(RingProximity.Capture, Near(Hole, Vector3.back));
            Assert.AreEqual(RingProximity.Capture, Near(Hole, Vector3.up));
        }

        [Test]
        public void Proximity_AngleLimit_StillApplies()
        {
            Assert.AreEqual(RingProximity.Capture, Near(Hole, Quaternion.Euler(0f, 39f, 0f) * Vector3.forward, 40f));
            Assert.AreEqual(RingProximity.Far, Near(Hole, Quaternion.Euler(41f, 0f, 0f) * Vector3.forward, 40f));
            Assert.AreEqual(RingProximity.Far, Near(Hole, Vector3.back, 40f));
        }

        [Test]
        public void Proximity_SlotTurnedWithTheLens_UsesTheSlotsAxis()
        {
            Vector3 axis = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
            Assert.AreEqual(RingProximity.Capture, RingStack.Proximity(Hole, axis, Hole, axis, Capture, Preview, 40f));
            Assert.AreEqual(RingProximity.Far, RingStack.Proximity(Hole, Vector3.forward, Hole, axis, Capture, Preview, 40f));
        }

        [Test]
        public void Proximity_ThreePiecesAtTheHoleCentre_EachOnlyAgainstItsOwnSlot()
        {
            // Every slot is at the same hole centre, so which piece is "near" depends only on the index it is tested
            // with: piece i is compared with slot i alone (no nearest-free-slot swap), in any order.
            var slotCentres = new[] { Hole, Hole, Hole };
            var pieceCentres = new[] { Hole + Vector3.up * 0.4f, Hole + Vector3.up * 0.05f, Hole + Vector3.down * 0.4f };
            var states = new RingProximity[3];
            for (int i = 0; i < 3; i++)
            {
                states[i] = RingStack.Proximity(pieceCentres[i], Vector3.forward, slotCentres[i], Vector3.forward, Capture, Preview, 180f);
            }
            Assert.AreEqual(RingProximity.Far, states[0], "L is held 40 cm away: not captured by M's or S's slot either");
            Assert.AreEqual(RingProximity.Capture, states[1], "M is in the hole");
            Assert.AreEqual(RingProximity.Far, states[2]);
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
    }
}
