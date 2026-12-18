using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// The modeler's lamp room v4 (02-gameplay.md §5 "Layout", LampRoom_Quest3.fbx measured in Blender 2026-12-12): interior
    /// Ø 4.4 m (the wall is a 16-gon, 2.16 m to its flat sides), the lens column 0.85 m, a wall shelf (top 0.80 m) and a
    /// display table (1.1 × 0.52 m, top 0.52 m) against the wall, the door on +Z. The player (capsule radius 0.25 m) starts at the model's
    /// Spawn_Point 1.55 m from the axis and walks round the lens; every prop is where a standing player reaches it.
    /// </summary>
    public sealed class LampRoomLayoutTests
    {
        private const float Tol = 1e-3f;
        private const float WallGap = 0.05f; // README: the display table's back edge is at least 5 cm from the wall (0.02 m tolerance)

        /// <summary>Corners of a rectangle of <paramref name="alongWall"/> × <paramref name="depth"/> m standing at a polar point, depth toward the axis.</summary>
        private static Vector3[] Corners(Vector3 centre, Vector2 size)
        {
            float angle = Mathf.Atan2(centre.z, centre.x) * Mathf.Rad2Deg;
            Vector3 along = LampRoomLayout.Tangent(angle) * (size.x * 0.5f);
            Vector3 radial = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * (size.y * 0.5f);
            return new[] { centre + along + radial, centre + along - radial, centre - along + radial, centre - along - radial };
        }

        private static float MinRadius(Vector3[] c)
        {
            float m = float.MaxValue;
            foreach (Vector3 p in c)
            {
                m = Mathf.Min(m, LampRoomLayout.Radius(p));
            }
            return m;
        }

        private static float MaxRadius(Vector3[] c)
        {
            float m = 0f;
            foreach (Vector3 p in c)
            {
                m = Mathf.Max(m, LampRoomLayout.Radius(p));
            }
            return m;
        }

        [Test]
        public void WallRadius_IsTheModelsSixteenSidedWall()
        {
            // Circumradius 2.2 m (interior Ø 4.4 m, README), flat sides at 2.2 × cos(11.25°) = 2.157 m.
            Assert.AreEqual(2.2f * Mathf.Cos(11.25f * Mathf.Deg2Rad), LampRoomLayout.WallRadius, 0.01f);
        }

        [Test]
        public void RingWidth_BetweenLensColumnAndWall_AtLeastOnePointTwoMetres()
        {
            Assert.GreaterOrEqual(LampRoomLayout.RingWidth, 1.2f);
        }

        [Test]
        public void Stand_InFrontOfTheHole_BodyClearOfTheColumn()
        {
            // 02-gameplay.md §5 (user 2026-12-12): no walking; the player stands 1.2 m from the axis on the door side, facing
            // the lens, the hole (facing the door) 0.48 m ahead.
            Assert.IsTrue(LampRoomLayout.IsWalkable(LampRoomLayout.Stand, LampRoomLayout.BodyRadius), "body clear of column and wall");
            Assert.AreEqual(0f, LampRoomLayout.Stand.y, Tol, "feet on the floor");
            Assert.AreEqual(0f, LampRoomLayout.Stand.x, Tol);
            Assert.AreEqual(180f, LampRoomLayout.StandYaw, Tol, "facing the lens (−Z)");
            var hole = new Vector3(0f, LampRoomLayout.LensHoleHeight, LampRoomLayout.LensHoleRadius);
            Assert.LessOrEqual(LampRoomLayout.FromStand(hole), 0.5f, "hole within reach ahead");
            Assert.AreEqual(1.55f, LampRoomLayout.ModelSpawn.z, Tol, "the model's Spawn_Point is kept for the art check");
        }

        [Test]
        public void PuzzleObjects_AreAllWithinReachOfTheStand()
        {
            // No walking: the matchbox table, the mirror, the lens pieces and the music box are all within reach.
            Vector3[] p =
            {
                LampRoomLayout.RepairTable, LampRoomLayout.LensTable, LampRoomLayout.MirrorStand, LampRoomLayout.Keepsake,
            };
            foreach (Vector3 q in p)
            {
                Assert.LessOrEqual(LampRoomLayout.FromStand(q), LampRoomLayout.ReachLimit, $"object at {q}");
            }
            foreach (Vector3 home in LampRoomLayout.PieceHomes)
            {
                Assert.LessOrEqual(LampRoomLayout.FromStand(home), LampRoomLayout.ReachLimit, $"piece at {home}");
            }
        }

        [Test]
        public void Tables_AreInsideTheWallClearOfTheColumnAndOfTheStand()
        {
            foreach (Vector3 t in new[] { LampRoomLayout.RepairTable, LampRoomLayout.LensTable })
            {
                Vector3[] c = Corners(t, LampRoomLayout.RepairTableSize);
                Assert.LessOrEqual(MaxRadius(c), LampRoomLayout.WallRadius, "inside the wall");
                Assert.GreaterOrEqual(MinRadius(c), LampRoomLayout.ColumnRadius, "clear of the lens column");
                foreach (Vector3 corner in c)
                {
                    Assert.GreaterOrEqual(LampRoomLayout.FromStand(corner), LampRoomLayout.BodyRadius, "not inside the player");
                }
            }
            Assert.Greater(LampRoomLayout.LensTable.x, 0f, "lens table at the player's left (+X)");
            Assert.Less(LampRoomLayout.RepairTable.x, 0f, "repair table at the player's right (−X)");
        }

        [Test]
        public void Pieces_LieFannedOnTheLensTable_EachWithItsOwnCentre()
        {
            Vector3 table = LampRoomLayout.LensTable;
            Vector3 along = LampRoomLayout.TowardStandAlong(LampRoomLayout.LensTablePolar);
            Vector3[] homes = LampRoomLayout.PieceHomes;
            float below = table.y + 0.02f;
            for (int i = homes.Length - 1; i >= 0; i--)
            {
                float r = LampRoomLayout.SpareLensDiameters[i] * 0.5f;
                Vector3 d = homes[i] - table;
                d.y = 0f;
                Assert.LessOrEqual(Mathf.Abs(Vector3.Dot(d, along)) + r, LampRoomLayout.RepairTableSize.x * 0.5f + 0.01f, $"piece {i} within the length");
                Assert.LessOrEqual(r, LampRoomLayout.RepairTableSize.y * 0.5f, $"piece {i} within the depth");
                float bottom = homes[i].y - LampRoomLayout.SpareLensPivotAboveSurface[i];
                Assert.AreEqual(below, bottom, Tol, $"piece {i} lifts free in L/M/S order");
                below = bottom + LampRoomLayout.SpareLensThickness[i];
                for (int j = i + 1; j < 3; j++)
                {
                    Vector3 e = homes[j] - homes[i];
                    e.y = 0f;
                    Assert.GreaterOrEqual(e.magnitude, 0.07f, $"pieces {i} and {j}: distinct centres (the grab picks the nearest)");
                }
            }
        }

        [Test]
        public void SingleLensCutPlan_OuterPieceRestsOnTable()
        {
            Vector3 outer = LampRoomLayout.StackHomes(1)[0];
            Assert.AreEqual(LampRoomLayout.LensTable.y + 0.02f, outer.y - LampRoomLayout.SpareLensPivotAboveSurface[0], Tol);
        }

        [Test]
        public void DisplayTable_MatchesTheModel()
        {
            // v4, measured in Blender (top planks, oriented box): centre (−1.139, −1.407) = Unity (1.139, 1.407), 1.1 × 0.52 m
            // (README ban 4), top 0.52 m; the back edge is at least 5 cm from the wall; the front edge is 1.55 m from the axis.
            Vector3 t = LampRoomLayout.DisplayTable;
            Assert.AreEqual(1.139f, t.x, 0.03f);
            Assert.AreEqual(1.407f, t.z, 0.03f);
            Assert.AreEqual(1.1f, LampRoomLayout.DisplayTableSize.x, Tol);
            Assert.AreEqual(0.52f, LampRoomLayout.DisplayTableSize.y, Tol);
            Assert.AreEqual(0.52f, t.y, Tol);
            Vector3[] c = Corners(t, LampRoomLayout.DisplayTableSize);
            Assert.LessOrEqual(MaxRadius(c), LampRoomLayout.WallRadius, "back corners inside the wall");
            Assert.GreaterOrEqual(LampRoomLayout.WallRadius - (LampRoomLayout.Radius(t) + LampRoomLayout.DisplayTableSize.y * 0.5f), WallGap - 0.02f,
                "back edge 5 cm from the wall");
            Assert.AreEqual(1.55f, LampRoomLayout.Radius(t) - LampRoomLayout.DisplayTableSize.y * 0.5f, 0.03f, "front edge");
            // A player still fits between the table's front edge and the lens column (body 0.5 m).
            Assert.GreaterOrEqual(LampRoomLayout.Radius(t) - LampRoomLayout.DisplayTableSize.y * 0.5f - LampRoomLayout.ColumnRadius,
                2f * LampRoomLayout.BodyRadius + 0.15f, "walkway between the display table and the lens");
        }

        [Test]
        public void DisplayTable_IsLeftOfTheDoorSeenFromTheRoom_AndClearOfTheDoorway()
        {
            // Standing at the start facing −Z, left is +X. The door is 0.7 m wide at x = 0 (hinge side +X, edge at x = 0.35,
            // wall at z = 2.16): the table's corner nearest the door edge is at least a body radius plus 0.25 m away, so
            // the door opens and a player walks past. (v4's 1.1 m table is longer toward the door than v3's 1.0 m one.)
            Vector3 t = LampRoomLayout.DisplayTable;
            Assert.Greater(t.x, 0f, "left of the door");
            var doorEdge = new Vector2(0.35f, 2.16f);
            float nearest = float.MaxValue;
            foreach (Vector3 p in Corners(t, LampRoomLayout.DisplayTableSize))
            {
                nearest = Mathf.Min(nearest, Vector2.Distance(doorEdge, new Vector2(p.x, p.z)));
            }
            Assert.GreaterOrEqual(nearest, LampRoomLayout.BodyRadius + 0.25f, "walkway to the door");
        }

        [Test]
        public void Shelf_MatchesTheModel_AndTheMusicBoxIsOnIt()
        {
            // Blender centre (1.749, −1.051) = Unity (−1.749, 1.051), 1.2 × 0.3 m, top 0.80 m.
            Vector3 s = LampRoomLayout.Shelf;
            Assert.AreEqual(-1.749f, s.x, 0.03f);
            Assert.AreEqual(1.051f, s.z, 0.03f);
            Assert.AreEqual(0.80f, s.y, Tol);
            // The box (the model's socket) lies within the shelf's length and depth.
            Vector3 box = LampRoomLayout.MusicBox;
            Vector3 along = LampRoomLayout.Tangent(LampRoomLayout.ShelfPolar.x);
            Vector3 d = box - s;
            d.y = 0f;
            Assert.LessOrEqual(Mathf.Abs(Vector3.Dot(d, along)), LampRoomLayout.ShelfSize.x * 0.5f - 0.1f, "along the shelf");
            Assert.LessOrEqual(Mathf.Abs(LampRoomLayout.Radius(box) - LampRoomLayout.Radius(s)), LampRoomLayout.ShelfSize.y * 0.5f, "across the shelf");
        }

        [Test]
        public void Props_AreAtHeightsAStandingPlayerReaches()
        {
            Assert.That(LampRoomLayout.RepairTablePolar.z, Is.InRange(0.7f, 0.8f), "table top");
            Assert.That(LampRoomLayout.DisplayTablePolar.z, Is.InRange(0.5f, 0.55f), "display table top (model)");
            Assert.That(LampRoomLayout.MusicBoxPolar.z, Is.InRange(0.7f, 0.9f), "shelf");
            Assert.That(LampRoomLayout.LensTablePolar.z, Is.InRange(0.7f, 0.8f), "lens table top");
            Assert.That(LampRoomLayout.KeepsakePolar.z, Is.InRange(0.7f, 1.0f), "music box stand top");
            Assert.That(LampRoomLayout.MirrorStandPolar.z, Is.InRange(0.9f, 1.3f), "mirror centre");
            Assert.Less(LampRoomLayout.MirrorStandPolar.z, LampRoomLayout.EyeHeight);
        }

        [Test]
        public void Mirror_IsTakenWithABentArm_NotAtTheEndOfAStraightOne()
        {
            // Regression (user 2026-12-12 "cannot take the mirror"): at 0.66 m from the stand its rim was 0.53–0.60 m from
            // the shoulder, the end of a straight arm, and only 6 cm around the rim took it.
            Assert.LessOrEqual(LampRoomLayout.FromStand(LampRoomLayout.MirrorStand), LampRoomLayout.MirrorReachLimit);
            // Right shoulder of a player facing the lens (−Z): 0.18 m to the −X side, 0.2 m under the eye.
            Vector3 shoulder = LampRoomLayout.Stand + new Vector3(-0.18f, LampRoomLayout.EyeHeight - 0.2f, 0f);
            Vector3 rimTop = LampRoomLayout.MirrorStand + Vector3.up * 0.135f;
            Assert.LessOrEqual(Vector3.Distance(shoulder, rimTop), 0.45f, "rim top from the shoulder");
            Assert.GreaterOrEqual(LampRoomLayout.MirrorRimReach, 0.08f, "rim reach");
        }

        [Test]
        public void Stands_DoNotOverlapTheTablesOrTheColumn()
        {
            // The mirror and music box stands have 0.32 m square tops (0.23 m to a corner); tables 0.6 × 0.5 m (0.39 m).
            foreach (Vector3 st in new[] { LampRoomLayout.MirrorStand, LampRoomLayout.Keepsake })
            {
                Assert.GreaterOrEqual(LampRoomLayout.Radius(st) - 0.16f, LampRoomLayout.ColumnRadius, "clear of the lens column");
                foreach (Vector3 t in new[] { LampRoomLayout.RepairTable, LampRoomLayout.LensTable })
                {
                    float d = Vector2.Distance(new Vector2(st.x, st.z), new Vector2(t.x, t.z));
                    Assert.GreaterOrEqual(d, 0.16f + 0.25f, $"stand at {st} clear of table at {t}");
                }
                Assert.GreaterOrEqual(LampRoomLayout.FromStand(st), LampRoomLayout.BodyRadius + 0.16f, "not inside the player");
            }
        }

        [Test]
        public void SpareLenses_LieOnTheDisplayTableWithoutOverlap()
        {
            // The model's homes (kept for the art check; the scene moves the pieces to PieceHomes on the lens table).
            // v4: the nested pieces L, M, S (Ø 45 / 31 / 18 cm) lie along the table's length, flat on the top; each disc
            // (centred on its pivot) is inside the 1.1 × 0.52 m top and clear of its neighbour.
            Vector3 table = LampRoomLayout.DisplayTable;
            Vector3 along = LampRoomLayout.Tangent(LampRoomLayout.DisplayTablePolar.x);
            Vector3 radial = new Vector3(Mathf.Cos(LampRoomLayout.DisplayTablePolar.x * Mathf.Deg2Rad), 0f,
                Mathf.Sin(LampRoomLayout.DisplayTablePolar.x * Mathf.Deg2Rad));
            for (int i = 0; i < 3; i++)
            {
                Vector3 home = LampRoomLayout.SpareLensHomes[i];
                float r = LampRoomLayout.SpareLensDiameters[i] * 0.5f;
                Vector3 d = home - table;
                Assert.That(home.y - 0.52f, Is.InRange(0.01f, 0.06f), $"piece {i} rests on the top (domes bulge up to 5 cm)");
                Assert.LessOrEqual(Mathf.Abs(Vector3.Dot(d, along)) + r, LampRoomLayout.DisplayTableSize.x * 0.5f, $"piece {i} within the length");
                Assert.LessOrEqual(Mathf.Abs(Vector3.Dot(d, radial)) + r, LampRoomLayout.DisplayTableSize.y * 0.5f, $"piece {i} within the depth");
                for (int j = i + 1; j < 3; j++)
                {
                    Vector3 e = LampRoomLayout.SpareLensHomes[j] - home;
                    e.y = 0f;
                    Assert.GreaterOrEqual(e.magnitude, r + LampRoomLayout.SpareLensDiameters[j] * 0.5f, $"pieces {i} and {j} do not overlap");
                }
            }
        }

        [Test]
        public void LensHole_IsInsideTheLensAndTheDiameterHoldsTheOuterPiece()
        {
            // Measured: slot at 0.72 m from the axis, 1.86 m up (the lens runs from 0.86 to 2.86 m); the outer piece fills the hole.
            Assert.AreEqual(0.45f, LampRoomLayout.LensHoleDiameter, Tol);
            Assert.AreEqual(LampRoomLayout.SpareLensDiameters[0], LampRoomLayout.LensHoleDiameter, Tol, "piece L = the hole");
            Assert.That(LampRoomLayout.LensHoleHeight, Is.InRange(0.86f + LampRoomLayout.LensHoleDiameter * 0.5f, 2.86f - LampRoomLayout.LensHoleDiameter * 0.5f));
            Assert.Less(LampRoomLayout.LensHoleRadius, LampRoomLayout.ColumnRadius, "the hole is inside the column the player cannot enter");
            Assert.Greater(LampRoomLayout.SpareLensDiameters[0], LampRoomLayout.SpareLensDiameters[1]);
            Assert.Greater(LampRoomLayout.SpareLensDiameters[1], LampRoomLayout.SpareLensDiameters[2]);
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
        public void MusicBox_IsOnTheSocketOfTheModel()
        {
            // LampRoom_Quest3.fbx v3 MusicBox_Socket = (1.946, −0.703, 0.80) in Blender, Unity (−1.946, 0.80, 0.703) (the import
            // mirrors X; measured in Blender 2026-12-12, BuildAll compares it with the imported socket).
            Vector3 box = LampRoomLayout.MusicBox;
            Assert.AreEqual(-1.946f, box.x, 0.03f);
            Assert.AreEqual(0.703f, box.z, 0.03f);
            Assert.AreEqual(0.80f, box.y, Tol);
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
