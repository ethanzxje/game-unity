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

            Assert.LessOrEqual(maxTravel, 0.55f + 0.01f, "stroke table: 0.55 m handle travel at most");
            // 02-gameplay.md "Rowing", note under the stroke table: from rest the drive is time-limited. The blade
            // goes 1.3 m/s × (1.0 s − one 0.15 s ramp) = 1.1 m through still water; at the oar's gearing (grip 0.40 m,
            // blade centre 1.505 m from the pin) that is 0.29–0.32 m of handle travel toward the bow.
            Assert.AreEqual(0.30f, maxZ - start.z, 0.02f, "push stroke from rest: the handle goes ~0.30 m toward the bow");
            Assert.AreEqual(0.31f, maxTravel, 0.02f, "time-limited drive from rest: ~0.31 m of handle travel");
        }

        [Test]
        public void Normal_BoatAtCruise_HandleUsesTheFullStrokeTravel()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            Vector3 start = script.HandPoint(Hand.Right);
            float maxTravel = 0f;
            var through = new Vector3(0f, 0f, 1.5f);

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, through, through);
                maxTravel = Mathf.Max(maxTravel, Vector3.Distance(start, script.HandPoint(Hand.Right)));
            }

            // Stroke table: on a moving boat the drive is travel-limited — the handle uses the 0.55 m and no more.
            Assert.LessOrEqual(maxTravel, 0.55f + 0.01f);
            Assert.GreaterOrEqual(maxTravel, 0.55f - 0.03f);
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
            float peak = 0f, peakAfterPlunge = 0f, time = 0f;
            Vector3 last = script.BladePoint(Hand.Right);
            float lastSweep = script.Sweep(Hand.Right);

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                time += Dt;
                Vector3 now = script.BladePoint(Hand.Right);
                float sweep = script.Sweep(Hand.Right);
                if (script.CurrentPhase(Hand.Right) == RowingScript.Phase.Drive)
                {
                    Vector3 d = now - last;
                    d.y = 0f;
                    // 02-gameplay.md stroke table: "peak blade speed" = the blade centre's speed across its face (the
                    // sweep direction, what BladeForces turns into thrust). The catch also slides the blade edge-on
                    // along the shaft while it drops in (lift change, up to ~1.4 m/s for 0.15 s); that is not stroke speed.
                    Vector3 push = OarMath.BladePushDirection(1f, 0.5f * (sweep + lastSweep));
                    peak = Mathf.Max(peak, Vector3.Dot(d, push) / Dt);
                    if (time > 0.2f)
                    {
                        // Once the blade is at its depth (catch = first 0.15 s) it moves across its face only.
                        peakAfterPlunge = Mathf.Max(peakAfterPlunge, d.magnitude / Dt);
                    }
                }
                last = now;
                lastSweep = sweep;
            }

            Assert.AreEqual(1.3f, peak, 0.05f, "stroke table: 1.3 m/s");
            Assert.AreEqual(1.3f, peakAfterPlunge, 0.05f, "after the catch the whole blade motion is the 1.3 m/s sweep");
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
            Assert.AreEqual(1, rest.StrokeIndex, "30 /min at rest too: 144 steps of 1/72 s are one stroke");
        }

        [Test]
        public void Rate_TenStrokes_TakeExactly1440Steps_NoDriftFromFloatSteps()
        {
            RowingScript script = Script();
            script.Begin(RowingStroke.Normal());
            int steps = 0;

            while (script.StrokeIndex < 10 && steps < 3000)
            {
                script.Advance(Dt, Vector3.zero, Vector3.zero);
                steps++;
            }

            // Bug 2026-12-12: 144 float steps of 1/72 s sum to 1.9999965 s < the 2 s period → 145 steps per stroke.
            Assert.AreEqual(1440, steps, "30 /min at 72 Hz = 144 steps per stroke, every stroke");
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
