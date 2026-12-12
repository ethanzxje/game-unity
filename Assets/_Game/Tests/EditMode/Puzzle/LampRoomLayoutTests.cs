using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// The widened lamp room (02-gameplay.md §5 "Layout", Art/blender/lamproom_wide.py): interior radius 3 m, the lens
    /// column 0.85 m, the player (capsule radius 0.25 m) stands at 2.3 m from the axis and walks round the lens; every
    /// prop is where a standing player reaches it.
    /// </summary>
    public sealed class LampRoomLayoutTests
    {
        private const float Tol = 1e-3f;
        private const float TableHalfDiagonal = 0.39f; // 0.6 × 0.5 m top

        [Test]
        public void RingWidth_BetweenLensColumnAndWall_AtLeastOnePointFourMetres()
        {
            Assert.GreaterOrEqual(LampRoomLayout.RingWidth, 1.4f);
        }

        [Test]
        public void Stand_IsInsideTheWalkableRingWithTheBodyClear()
        {
            Assert.IsTrue(LampRoomLayout.IsWalkable(LampRoomLayout.Stand, LampRoomLayout.BodyRadius));
            Assert.AreEqual(0f, LampRoomLayout.Stand.y, Tol, "feet on the floor");
        }

        [Test]
        public void Table_StaysInsideTheWallAndLeavesRoomToStandBetweenItAndTheLens()
        {
            Vector3 t = LampRoomLayout.RepairTable;
            float r = LampRoomLayout.Radius(t);
            Assert.LessOrEqual(r + TableHalfDiagonal, LampRoomLayout.WallRadius, "table clear of the wall");
            float gap = r - TableHalfDiagonal - LampRoomLayout.ColumnRadius;
            Assert.GreaterOrEqual(gap, 2f * LampRoomLayout.BodyRadius + 0.3f, "a player fits between the table and the lens");
        }

        [Test]
        public void Tray_StaysInsideTheWallAndLeavesRoomToWalkBetweenItAndTheLens()
        {
            Vector3 t = LampRoomLayout.RingTray;
            float r = LampRoomLayout.Radius(t);
            Assert.LessOrEqual(r + 0.33f, LampRoomLayout.WallRadius, "0.52 × 0.42 m tray clear of the wall");
            Assert.GreaterOrEqual(r - 0.33f - LampRoomLayout.ColumnRadius, 2f * LampRoomLayout.BodyRadius + 0.3f);
        }

        [Test]
        public void Props_AreAtHeightsAStandingPlayerReaches()
        {
            Assert.That(LampRoomLayout.RepairTablePolar.z, Is.InRange(0.7f, 0.8f), "table top");
            Assert.That(LampRoomLayout.RingTrayPolar.z, Is.InRange(0.7f, 0.8f), "tray");
            Assert.That(LampRoomLayout.MusicBoxPolar.z, Is.InRange(0.7f, 0.9f), "desk");
            Assert.That(LampRoomLayout.MirrorStandPolar.z, Is.InRange(0.9f, 1.3f), "mirror centre");
            Assert.Less(LampRoomLayout.MirrorStandPolar.z, LampRoomLayout.EyeHeight);
        }

        [Test]
        public void Props_AreFarEnoughApartToWalkBetween()
        {
            Vector3[] p =
            {
                LampRoomLayout.RepairTable, LampRoomLayout.MirrorStand, LampRoomLayout.RingTray, LampRoomLayout.MusicBox,
            };
            for (int i = 0; i < p.Length; i++)
            {
                for (int j = i + 1; j < p.Length; j++)
                {
                    float d = Vector2.Distance(new Vector2(p[i].x, p[i].z), new Vector2(p[j].x, p[j].z));
                    Assert.GreaterOrEqual(d, 1.2f, $"props {i} and {j}");
                }
            }
        }

        [Test]
        public void MirrorStand_StandsInTheBeamOfTheWestWindow()
        {
            // Afternoon sun: azimuth 270° (from −X), through the pane centred on 180° (1.15 m wide at the wall).
            Vector3 m = LampRoomLayout.MirrorStand;
            Assert.Less(m.x, -2f, "west side");
            Assert.LessOrEqual(Mathf.Abs(m.z), 0.58f, "inside the pane's width");
        }

        [Test]
        public void MusicBox_IsOnTheDeskOfTheModel()
        {
            // LampRoom_Wide.fbx MusicBox_Socket = (2.749, -0.852, 0.80) in Blender, Unity (-2.749, 0.80, 0.852) (the import mirrors
            // X; BuildAll logged the socket there, 2026-12-12).
            Vector3 box = LampRoomLayout.MusicBox;
            Assert.AreEqual(-2.749f, box.x, 0.03f);
            Assert.AreEqual(0.852f, box.z, 0.03f);
            Assert.AreEqual(0.80f, box.y, Tol);
        }

        [Test]
        public void Point_Polar_AngleFromPlusXTowardPlusZ()
        {
            Vector3 a = LampRoomLayout.Point(new Vector3(0f, 2f, 0.5f));
            Assert.AreEqual(2f, a.x, Tol);
            Assert.AreEqual(0.5f, a.y, Tol);
            Assert.AreEqual(0f, a.z, Tol);
            Vector3 b = LampRoomLayout.Point(new Vector3(90f, 2f, 0f));
            Assert.AreEqual(0f, b.x, Tol);
            Assert.AreEqual(2f, b.z, Tol);
        }

        [Test]
        public void YawTowardAxis_FromTheDoorSide_IsHalfTurn()
        {
            Assert.AreEqual(180f, Mathf.Abs(LampRoomLayout.YawTowardAxis(new Vector3(0f, 0f, 2f))), Tol);
            Assert.AreEqual(90f, LampRoomLayout.YawTowardAxis(new Vector3(-2f, 0f, 0f)), Tol, "west side faces +X");
        }

        [Test]
        public void KeyFacingAxisYaw_TurnsTheKeyShaftToTheAxis()
        {
            // The key shaft is the box's -right (LampRoomBuilder.PlaceMusicBox); the old seated layout had yaw 90° for a
            // box north of the lens with the player south of it.
            Assert.AreEqual(90f, LampRoomLayout.KeyFacingAxisYaw(new Vector3(0f, 0f, -1f)), Tol);
            Vector3 box = LampRoomLayout.MusicBox;
            Vector3 shaft = -(Quaternion.Euler(0f, LampRoomLayout.KeyFacingAxisYaw(box), 0f) * Vector3.right);
            Vector3 toAxis = new Vector3(-box.x, 0f, -box.z).normalized;
            Assert.AreEqual(1f, Vector3.Dot(shaft, toAxis), Tol);
        }
    }
}
