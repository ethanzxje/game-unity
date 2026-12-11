using MyVrGame.Boat;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// RowingScript against 02-gameplay.md "Rowing", stroke table: handle travel, rate, blade depth, which oar works,
    /// and the blade speed given through the water (a moving boat shortens the drive).
    /// </summary>
    public sealed class RowingScriptTests
    {
        private const float Dt = 1f / 72f;
        private const float PinHeight = 0.5f;

        private static OarGeometry Oar(float side)
        {
            return new OarGeometry
            {
                Pin = new Vector3(side * 0.66f, PinHeight, -0.45f), Side = side, Inboard = 0.4f, Outboard = 1.73f,
                BladeLength = 0.45f, BladeWidth = 0.155f, SweepMin = -60f * Mathf.Deg2Rad, SweepMax = 60f * Mathf.Deg2Rad,
                LiftMin = -32f * Mathf.Deg2Rad, LiftMax = 12f * Mathf.Deg2Rad,
            };
        }

        private static RowingScript Script()
        {
            return new RowingScript(Oar(-1f), Oar(1f), RowerGeometry.Default(PinHeight));
        }

        [Test]
        public void Normal_BoatAtRest_HandleTravelsAtMostTheStrokeTravel_PushTowardTheBow()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            Vector3 start = script.HandPoint(Hand.Right);
            float maxTravel = 0f, maxZ = start.z;

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                maxTravel = Mathf.Max(maxTravel, Vector3.Distance(start, script.HandPoint(Hand.Right)));
                maxZ = Mathf.Max(maxZ, script.HandPoint(Hand.Right).z);
            }

            Assert.LessOrEqual(maxTravel, 0.55f + 0.01f, "stroke table: 0.55 m handle travel");
            Assert.Greater(maxZ, start.z + 0.3f, "push stroke: the handle goes toward the bow");
        }

        [Test]
        public void Normal_OneCycle_Takes2Seconds_30PerMinute()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            int steps = 0;

            while (script.StrokeIndex < 3 && steps < 2000)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                steps++;
            }

            Assert.AreEqual(6f, steps * Dt, 0.05f, "3 strokes at 30 /min");
        }

        [Test]
        public void Drive_BladeCentreReachesTheStrokeDepth_RecoveryCarriesTheTipClear()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            float lowest = float.MaxValue;
            float lowestTipInRecovery = float.MaxValue;

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                lowest = Mathf.Min(lowest, script.BladePoint(Hand.Left).y);
                if (script.CurrentPhase(Hand.Left) == RowingScript.Phase.Recover)
                {
                    Vector3 tip = OarMath.OutboardPoint(Oar(-1f), 1.73f, script.Sweep(Hand.Left), script.Lift(Hand.Left));
                    lowestTipInRecovery = Mathf.Min(lowestTipInRecovery, tip.y);
                }
            }

            Assert.AreEqual(-0.2f, lowest, 0.005f, "stroke table: blade depth 0.2 m");
            Assert.AreEqual(0.15f, lowestTipInRecovery, 0.005f, "carried back 0.15 m above the water");
        }

        [Test]
        public void Drive_BladeSpeedThroughStillWater_IsTheStrokeBladeSpeed()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            float peak = 0f;
            Vector3 last = script.BladePoint(Hand.Right);

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                Vector3 now = script.BladePoint(Hand.Right);
                if (script.CurrentPhase(Hand.Right) == RowingScript.Phase.Drive)
                {
                    Vector3 d = now - last;
                    d.y = 0f;
                    peak = Mathf.Max(peak, d.magnitude / Dt);
                }
                last = now;
            }

            Assert.AreEqual(1.3f, peak, 0.05f, "stroke table: 1.3 m/s");
        }

        [Test]
        public void Drive_BoatMoving_HandlesMoveFaster_DriveEndsEarlier()
        {
            RowingScript rest = Script();
            RowingScript moving = Script();
            rest.Begin(RowingStroke.Normal());
            moving.Begin(RowingStroke.Normal());
            int restSteps = 0, movingSteps = 0;
            // Boat moving forward at 1.5 m/s: at the blade the boat goes +Z through the water.
            var through = new Vector3(0f, 0f, 1.5f);

            for (int i = 0; i < 144; i++)
            {
                rest.Advance(Dt, Vector3.zero, Vector3.zero);
                moving.Advance(Dt, through, through);
                restSteps += rest.AnyBladeDriving ? 1 : 0;
                movingSteps += moving.AnyBladeDriving ? 1 : 0;
            }

            Assert.Less(movingSteps, restSteps, "the planted blade is passed sooner by a moving boat");
            Assert.AreEqual(1, moving.StrokeIndex, "the rate stays 30 /min");
        }

        [Test]
        public void OneOar_OnlyThatBladeGoesIn_OtherStaysInTheAir()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.OneOar(BoatSide.Right));
            float lowestLeft = float.MaxValue, lowestRight = float.MaxValue;

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                lowestLeft = Mathf.Min(lowestLeft, script.BladePoint(Hand.Left).y);
                lowestRight = Mathf.Min(lowestRight, script.BladePoint(Hand.Right).y);
            }

            Assert.Less(lowestRight, 0f);
            Assert.Greater(lowestLeft, 0.1f);
        }

        [Test]
        public void Pivot_OneHandlePushesTheOtherPulls()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Pivot(BoatSide.Right));
            float left0 = script.Sweep(Hand.Left), right0 = script.Sweep(Hand.Right);

            for (int i = 0; i < 36; i++)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
            }

            Assert.Greater(script.Sweep(Hand.Left), left0, "bow to starboard: the port oar pushes");
            Assert.Less(script.Sweep(Hand.Right), right0, "the starboard oar pulls");
        }

        [Test]
        public void Stop_BladesLeaveTheWater_ScriptEndsAfterTheStroke()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            for (int i = 0; i < 30; i++)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
            }

            script.Stop();
            for (int i = 0; i < 200; i++)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
            }

            Assert.IsFalse(script.Running);
            Assert.IsFalse(script.AnyBladeWorking);
            Assert.Greater(script.BladePoint(Hand.Right).y, 0.1f);
        }

        [Test]
        public void Trapezoid_RampsAndPlateau()
        {
            Assert.AreEqual(0f, RowingScript.Trapezoid(0f, 0.2f));
            Assert.AreEqual(0.5f, RowingScript.Trapezoid(0.1f, 0.2f), 1e-5f);
            Assert.AreEqual(1f, RowingScript.Trapezoid(0.5f, 0.2f));
            Assert.AreEqual(0.5f, RowingScript.Trapezoid(0.9f, 0.2f), 1e-5f);
            Assert.AreEqual(0f, RowingScript.Trapezoid(1f, 0.2f));
        }
    }
}
