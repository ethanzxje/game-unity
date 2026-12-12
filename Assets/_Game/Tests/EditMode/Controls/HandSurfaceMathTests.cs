using System;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Controls.Tests
{
    /// <summary>
    /// 02-gameplay.md controls "Hand visual vs. world" + tuning "Hand visual": the hand visual stops at surfaces and
    /// slides along them (palm sphere 4 cm, 4 mm skin); 07-comfort.md "Hands": ghost hand past 30 mm.
    /// </summary>
    public sealed class HandSurfaceMathTests
    {
        private const float Radius = 0.04f;
        private const float Skin = 0.004f;
        private const float Tolerance = 1e-4f;

        /// <summary>Half-spaces swept by a sphere: the analytic stand-in for the physics sphere cast.</summary>
        private sealed class PlaneWorld : ISurfaceSweep
        {
            private readonly Vector3[] points;
            private readonly Vector3[] normals;
            public int Sweeps;

            public PlaneWorld(Vector3[] points, Vector3[] normals)
            {
                this.points = points;
                this.normals = normals;
            }

            public bool Sweep(Vector3 origin, Vector3 direction, float distance, out float hitDistance, out Vector3 normal)
            {
                Sweeps++;
                hitDistance = float.PositiveInfinity;
                normal = Vector3.zero;
                for (int i = 0; i < points.Length; i++)
                {
                    float gap = Vector3.Dot(origin - points[i], normals[i]) - Radius;
                    float approach = -Vector3.Dot(direction, normals[i]);
                    if (gap < 0f || approach <= 1e-6f)
                    {
                        continue; // overlapping at the start, or not moving toward it: not reported (as the sphere cast)
                    }
                    float t = gap / approach;
                    if (t <= distance && t < hitDistance)
                    {
                        hitDistance = t;
                        normal = normals[i];
                    }
                }
                return hitDistance < float.PositiveInfinity;
            }
        }

        private static PlaneWorld Table()
        {
            return new PlaneWorld(new[] { Vector3.zero }, new[] { Vector3.up });
        }

        private static PlaneWorld TableAndWall()
        {
            // Table top at y = 0, wall face at x = 0.5 facing the hand (−X).
            return new PlaneWorld(new[] { Vector3.zero, new Vector3(0.5f, 0f, 0f) }, new[] { Vector3.up, Vector3.left });
        }

        [Test]
        public void Solve_NothingInTheWay_ReachesTheTrackedPalm()
        {
            var target = new Vector3(0.3f, 0.5f, -0.2f);

            Vector3 p = HandSurfaceMath.Solve(new Vector3(0f, 0.2f, 0f), target, Table(), Skin);

            Assert.AreEqual(0f, (p - target).magnitude, Tolerance);
        }

        [Test]
        public void Solve_TrackedPalmInsideTable_StopsOneSkinAboveTheSurface()
        {
            Vector3 p = HandSurfaceMath.Solve(new Vector3(0f, 0.2f, 0f), new Vector3(0f, -0.1f, 0f), Table(), Skin);

            Assert.AreEqual(Radius + Skin, p.y, Tolerance, "sphere rests a skin above the table top");
            Assert.AreEqual(0f, p.x, Tolerance);
            Assert.AreEqual(0f, p.z, Tolerance);
        }

        [Test]
        public void Solve_ObliqueIntoTable_SlidesAlongItToAboveTheTrackedPalm()
        {
            Vector3 p = HandSurfaceMath.Solve(new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, -0.1f, 0.1f), Table(), Skin);

            Assert.AreEqual(Radius + Skin, p.y, Tolerance);
            Assert.AreEqual(0.3f, p.x, Tolerance, "the blocked hand ends at the closest surface point to the tracked palm");
            Assert.AreEqual(0.1f, p.z, Tolerance);
        }

        [Test]
        public void Solve_HandDragsUnderTheTableTopForManyFrames_VisualFollowsOnTopAndNeverSinks()
        {
            PlaneWorld world = Table();
            var p = new Vector3(0f, 0.2f, 0f);
            for (int frame = 0; frame < 200; frame++)
            {
                // Tracked palm 6 cm inside, circling: every move grazes the surface.
                float a = frame * 0.05f;
                var target = new Vector3(0.2f * Mathf.Cos(a), -0.06f, 0.2f * Mathf.Sin(a));
                p = HandSurfaceMath.Solve(p, target, world, Skin);

                Assert.GreaterOrEqual(p.y, Radius + Skin - Tolerance, $"frame {frame}: no creep into the skin");
                Assert.LessOrEqual(p.y, Radius + Skin + Tolerance, $"frame {frame}: stays on the surface");
                Assert.AreEqual(target.x, p.x, 1e-3f, $"frame {frame}");
                Assert.AreEqual(target.z, p.z, 1e-3f, $"frame {frame}");
            }
        }

        [Test]
        public void Solve_IntoTheCornerOfTableAndWall_RestsInTheCreaseAndStillSlidesAlongIt()
        {
            Vector3 p = HandSurfaceMath.Solve(new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, -0.1f, 0.3f), TableAndWall(), Skin);

            Assert.AreEqual(Radius + Skin, p.y, Tolerance, "on the table");
            Assert.AreEqual(0.5f - Radius - Skin, p.x, Tolerance, "against the wall");
            Assert.AreEqual(0.3f, p.z, Tolerance, "free along the crease");
        }

        [Test]
        public void Solve_TrackedPalmComesBackOut_VisualLeavesTheSurfaceAtOnce()
        {
            var resting = new Vector3(0.1f, Radius + Skin, 0f);
            var target = new Vector3(0.1f, 0.15f, 0.05f);

            Vector3 p = HandSurfaceMath.Solve(resting, target, Table(), Skin);

            Assert.AreEqual(0f, (p - target).magnitude, Tolerance);
        }

        [Test]
        public void Solve_UsesAtMostMaxSweeps_AndAllocatesNothing()
        {
            PlaneWorld world = TableAndWall();
            var from = new Vector3(0f, 0.2f, 0f);
            var target = new Vector3(0.8f, -0.1f, 0.3f);
            HandSurfaceMath.Solve(from, target, world, Skin); // warm up (JIT)
            world.Sweeps = 0;

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                HandSurfaceMath.Solve(from, target, world, Skin);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.AreEqual(0, after - before, "bytes for 200 solves");
            Assert.LessOrEqual(world.Sweeps, 200 * HandSurfaceMath.MaxSweeps);
        }

        [Test]
        public void Solve_ZeroMove_StaysAndDoesNotSweep()
        {
            PlaneWorld world = Table();
            var p = new Vector3(0f, 0.2f, 0f);

            Vector3 result = HandSurfaceMath.Solve(p, p, world, Skin);

            Assert.AreEqual(p, result);
            Assert.AreEqual(0, world.Sweeps);
        }

        [Test]
        public void Advance_HeadOn_StopsOneSkinShort()
        {
            float travel = HandSurfaceMath.Advance(0.1f, Vector3.down, Vector3.up, Skin);

            Assert.AreEqual(0.1f - Skin, travel, 1e-6f);
        }

        [Test]
        public void Advance_GrazingMove_KeepsTheSkinAlongTheNormal()
        {
            // 30° to the surface: the centre may only go as far as leaves the skin measured along the normal.
            Vector3 direction = new Vector3(Mathf.Cos(30f * Mathf.Deg2Rad), -Mathf.Sin(30f * Mathf.Deg2Rad), 0f);

            float travel = HandSurfaceMath.Advance(0.1f, direction, Vector3.up, Skin);

            Assert.AreEqual(0.1f - Skin / 0.5f, travel, 1e-6f);
        }

        [Test]
        public void Advance_HitCloserThanTheSkin_IsZeroNotNegative()
        {
            Assert.AreEqual(0f, HandSurfaceMath.Advance(0.001f, Vector3.down, Vector3.up, Skin), 0f);
        }

        [Test]
        public void Slide_RemovesOnlyTheMoveIntoTheSurface()
        {
            Vector3 into = HandSurfaceMath.Slide(new Vector3(0.1f, -0.2f, 0.05f), Vector3.up);
            Vector3 away = HandSurfaceMath.Slide(new Vector3(0.1f, 0.2f, 0.05f), Vector3.up);

            Assert.AreEqual(0f, (into - new Vector3(0.1f, 0f, 0.05f)).magnitude, 1e-6f);
            Assert.AreEqual(0f, (away - new Vector3(0.1f, 0.2f, 0.05f)).magnitude, 1e-6f, "a move away from the surface is kept whole");
        }

        [Test]
        public void SlideAlongCrease_KeepsOnlyTheCreaseDirection_ParallelSurfacesGiveZero()
        {
            Vector3 along = HandSurfaceMath.SlideAlongCrease(new Vector3(0.3f, -0.2f, 0.1f), Vector3.up, Vector3.left);
            Vector3 none = HandSurfaceMath.SlideAlongCrease(new Vector3(0.3f, -0.2f, 0.1f), Vector3.up, Vector3.up);

            Assert.AreEqual(0f, (along - new Vector3(0f, 0f, 0.1f)).magnitude, 1e-6f);
            Assert.AreEqual(Vector3.zero, none);
        }

        [Test]
        public void GhostVisible_OnlyPast30mm_AndOnlyWhileTracked()
        {
            // 07-comfort.md "Hands": ghost hand when the tracked hand is more than 30 mm from the visual.
            Assert.IsFalse(HandSurfaceMath.GhostVisible(true, 0.029f, 0.03f));
            Assert.IsFalse(HandSurfaceMath.GhostVisible(true, 0.03f, 0.03f), "at the limit: hidden");
            Assert.IsTrue(HandSurfaceMath.GhostVisible(true, 0.031f, 0.03f));
            Assert.IsFalse(HandSurfaceMath.GhostVisible(false, 0.2f, 0.03f), "an untracked hand has no ghost");
        }

        [Test]
        public void GhostAlpha_ZeroAtTheLimit_RisesMonotonicallyToFullOverTheFadeRange()
        {
            Assert.AreEqual(0f, HandSurfaceMath.GhostAlpha(0.02f, 0.03f, 0.03f, 0.35f), 0f);
            Assert.AreEqual(0f, HandSurfaceMath.GhostAlpha(0.03f, 0.03f, 0.03f, 0.35f), 0f);
            Assert.AreEqual(0.175f, HandSurfaceMath.GhostAlpha(0.045f, 0.03f, 0.03f, 0.35f), 1e-5f, "half way");
            Assert.AreEqual(0.35f, HandSurfaceMath.GhostAlpha(0.06f, 0.03f, 0.03f, 0.35f), 1e-6f);
            Assert.AreEqual(0.35f, HandSurfaceMath.GhostAlpha(0.5f, 0.03f, 0.03f, 0.35f), 1e-6f, "never above the set opacity");
            float last = 0f;
            for (float s = 0.03f; s <= 0.06f; s += 0.001f)
            {
                float a = HandSurfaceMath.GhostAlpha(s, 0.03f, 0.03f, 0.35f);
                Assert.GreaterOrEqual(a, last);
                last = a;
            }
        }

        [Test]
        public void PushedDownThroughTop_TrackedPalmStraightOrSteeplyBelow_True()
        {
            // User 2026-12-12: pressing a hand down through the 4 cm repair-table top must not drop the visual under it.
            Vector3 visual = new Vector3(0f, 0.78f, 0f);
            Assert.IsTrue(HandSurfaceMath.PushedDownThroughTop(visual, visual + Vector3.down * 0.3f), "straight down");
            Assert.IsTrue(HandSurfaceMath.PushedDownThroughTop(visual, visual + new Vector3(0.1f, -0.3f, 0f)), "steeply down");
        }

        [Test]
        public void PushedDownThroughTop_WallSideUpOrSamePoint_False()
        {
            Vector3 visual = new Vector3(0f, 1.2f, 0f);
            Assert.IsFalse(HandSurfaceMath.PushedDownThroughTop(visual, visual + Vector3.right * 0.3f), "through a wall: snap still allowed");
            Assert.IsFalse(HandSurfaceMath.PushedDownThroughTop(visual, visual + Vector3.up * 0.3f), "came up through from below");
            Assert.IsFalse(HandSurfaceMath.PushedDownThroughTop(visual, visual + new Vector3(0.3f, -0.2f, 0f)), "shallower than 45 degrees");
            Assert.IsFalse(HandSurfaceMath.PushedDownThroughTop(visual, visual), "no separation");
        }

        [Test]
        public void ShouldSnap_FreeTrackedPalmPast25cm_OrAnyPast60cm()
        {
            // 02-gameplay.md tuning "Hand visual": snap 0.25 m (tracked palm in free space), reset 0.6 m (always).
            Assert.IsFalse(HandSurfaceMath.ShouldSnap(0.2f, true, 0.25f, 0.6f), "close: keep sliding");
            Assert.IsTrue(HandSurfaceMath.ShouldSnap(0.3f, true, 0.25f, 0.6f), "came out on the far side of something thin");
            Assert.IsFalse(HandSurfaceMath.ShouldSnap(0.3f, false, 0.25f, 0.6f), "still inside a wall: stay outside it");
            Assert.IsTrue(HandSurfaceMath.ShouldSnap(0.7f, false, 0.25f, 0.6f), "rig moved (recenter, scene change)");
        }
    }
}
