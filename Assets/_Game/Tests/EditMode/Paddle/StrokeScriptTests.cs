using MyVrGame.Boat;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Paddle.Tests
{
    /// <summary>StrokeScript pose generator against the stroke table of 02-gameplay.md "Paddling".</summary>
    public sealed class StrokeScriptTests
    {
        private const float Dt = 1f / 72f;

        private struct Trace
        {
            public float MaxDepth;
            public float PeakBladeSpeed;
            public float WetTime;
            public float LowerHandTravel;
            public float MaxHandStep;
            public float MinAirTipHeight;
            public float CycleTime;
        }

        private static float TipY(StrokeScript s, StrokeGeometry g)
        {
            return (s.BladeCenter - s.PaddleRotation * Vector3.up * g.BladeCenterY).y;
        }

        private static Trace RunOneCycle(StrokeParams pattern, Vector3 boatPointVelocity)
        {
            StrokeGeometry g = StrokeGeometry.Default;
            var script = new StrokeScript(g);
            script.Begin(pattern);
            var trace = new Trace { MinAirTipHeight = float.PositiveInfinity };
            Vector3 previousBlade = script.BladeCenter;
            Vector3 previousLeft = script.LeftHand.position, previousRight = script.RightHand.position;
            float handMinZ = float.PositiveInfinity, handMaxZ = float.NegativeInfinity;
            int steps = 0;
            while (script.StrokeIndex < 1 && steps < 1000)
            {
                script.Advance(Dt, boatPointVelocity);
                steps++;
                bool pulling = script.CurrentPhase == StrokeScript.Phase.Pull || script.CurrentPhase == StrokeScript.Phase.Lift;
                Vector3 blade = script.BladeCenter;
                if (script.StrokeIndex < 1)
                {
                    trace.MaxHandStep = Mathf.Max(trace.MaxHandStep, (script.LeftHand.position - previousLeft).magnitude);
                    trace.MaxHandStep = Mathf.Max(trace.MaxHandStep, (script.RightHand.position - previousRight).magnitude);
                }
                if (pulling)
                {
                    trace.MaxDepth = Mathf.Max(trace.MaxDepth, -blade.y);
                    Vector3 horizontal = blade - previousBlade;
                    horizontal.y = 0f;
                    // Speed through the water = speed in the boat minus the water streaming past.
                    float through = horizontal.magnitude / Dt - Mathf.Max(0f, -Vector3.Dot(boatPointVelocity, script.PullDirection));
                    trace.PeakBladeSpeed = Mathf.Max(trace.PeakBladeSpeed, through);
                    if (TipY(script, g) < 0f)
                    {
                        trace.WetTime += Dt;
                    }
                    handMinZ = Mathf.Min(handMinZ, script.RightHand.position.z);
                    handMaxZ = Mathf.Max(handMaxZ, script.RightHand.position.z);
                }
                else if (script.CurrentPhase == StrokeScript.Phase.Recover)
                {
                    trace.MinAirTipHeight = Mathf.Min(trace.MinAirTipHeight, TipY(script, g));
                }
                previousBlade = blade;
                previousLeft = script.LeftHand.position;
                previousRight = script.RightHand.position;
            }
            trace.LowerHandTravel = handMaxZ - handMinZ;
            trace.CycleTime = steps * Dt;
            return trace;
        }

        [Test]
        public void Normal_AtRest_MatchesTheStrokeTable()
        {
            Trace t = RunOneCycle(StrokeParams.Normal(BoatSide.Right, false), Vector3.zero);

            Assert.AreEqual(0.25f, t.MaxDepth, 0.005f, "blade depth 0.25 m");
            Assert.AreEqual(1.2f, t.PeakBladeSpeed, 0.06f, "peak blade speed 1.2 m/s");
            Assert.AreEqual(1.0f, t.WetTime, 0.12f, "catch → exit 1.0 s");
            Assert.AreEqual(1.5f, t.CycleTime, 0.03f, "1.0 s + 0.5 s recovery → 40 strokes/min");
            Assert.AreEqual(0.7f, t.LowerHandTravel, 0.15f, "lower hand travel 0.7 m");
        }

        [Test]
        public void Hard_AtRest_MatchesTheStrokeTable()
        {
            Trace t = RunOneCycle(StrokeParams.Hard(BoatSide.Left, false), Vector3.zero);

            Assert.AreEqual(0.30f, t.MaxDepth, 0.005f, "blade depth 0.30 m");
            Assert.AreEqual(2.5f, t.PeakBladeSpeed, 0.13f, "peak blade speed 2.5 m/s");
            Assert.AreEqual(1.0f, t.CycleTime, 0.03f, "0.7 s + 0.3 s recovery → 60 strokes/min");
            Assert.AreEqual(0.9f, t.LowerHandTravel, 0.2f, "lower hand travel 0.9 m");
        }

        [Test]
        public void Sweep_AtRest_MatchesTheStrokeTable()
        {
            Trace t = RunOneCycle(StrokeParams.Sweep(BoatSide.Right), Vector3.zero);

            Assert.AreEqual(0.20f, t.MaxDepth, 0.005f, "blade depth 0.20 m");
            Assert.AreEqual(1.2f, t.PeakBladeSpeed, 0.06f, "peak blade speed 1.2 m/s");
            Assert.AreEqual(1.7f, t.CycleTime, 0.03f, "1.2 s + 0.5 s recovery");
        }

        [Test]
        public void Normal_BoatMoving_KeepsTheBladeSpeedThroughTheWaterAndStaysInReach()
        {
            // Boat at 1.5 m/s: the water streams aft past the blade; the pull must still slip at ≤ 1.2 m/s.
            Trace t = RunOneCycle(StrokeParams.Normal(BoatSide.Right, false), new Vector3(0f, 0f, 1.5f));

            Assert.AreEqual(1.2f, t.PeakBladeSpeed, 0.06f, "power = blade speed through the water");
            Assert.Less(t.WetTime, 1.0f, "the blade runs out of reach before 1.0 s at speed");
            Assert.AreEqual(1.5f, t.CycleTime, 0.03f, "the rate stays 40 strokes/min");
        }

        [Test]
        public void Recovery_BladeStaysClearOfTheWater()
        {
            Trace normal = RunOneCycle(StrokeParams.Normal(BoatSide.Right, true), Vector3.zero);
            Trace sweep = RunOneCycle(StrokeParams.Sweep(BoatSide.Left), Vector3.zero);

            Assert.Greater(normal.MinAirTipHeight, 0.02f);
            Assert.Greater(sweep.MinAirTipHeight, 0.02f);
        }

        [Test]
        public void Hands_NeverJump()
        {
            // A hand that moves more than 6 m/s between two steps is a discontinuity in the script, not a stroke.
            Trace normal = RunOneCycle(StrokeParams.Normal(BoatSide.Right, true), new Vector3(0f, 0f, 1.5f));
            Trace hard = RunOneCycle(StrokeParams.Hard(BoatSide.Right, true), new Vector3(0f, 0f, 2f));
            Trace sweep = RunOneCycle(StrokeParams.Sweep(BoatSide.Right), Vector3.zero);

            Assert.Less(normal.MaxHandStep / Dt, 6f);
            Assert.Less(hard.MaxHandStep / Dt, 8f);
            Assert.Less(sweep.MaxHandStep / Dt, 6f);
        }

        [Test]
        public void LeftAndRight_AreMirrorImages()
        {
            var right = new StrokeScript(StrokeGeometry.Default);
            var left = new StrokeScript(StrokeGeometry.Default);
            right.Begin(StrokeParams.Normal(BoatSide.Right, false));
            left.Begin(StrokeParams.Normal(BoatSide.Left, false));

            for (int i = 0; i < 150; i++)
            {
                right.Advance(Dt, new Vector3(0f, 0f, 0.8f));
                left.Advance(Dt, new Vector3(0f, 0f, 0.8f));
                Vector3 r = right.RightHand.position, l = left.RightHand.position;
                Assert.AreEqual(r.x, -l.x, 1e-4f);
                Assert.AreEqual(r.y, l.y, 1e-4f);
                Assert.AreEqual(r.z, l.z, 1e-4f);
                Assert.AreEqual(right.BladeCenter.x, -left.BladeCenter.x, 1e-4f);
            }
        }

        [Test]
        public void Alternate_SwitchesSidesEveryStroke_AndStopParksTheBladeInTheAir()
        {
            StrokeGeometry g = StrokeGeometry.Default;
            var script = new StrokeScript(g);
            script.Begin(StrokeParams.Normal(BoatSide.Right, true));
            Assert.AreEqual(BoatSide.Right, script.Side);

            while (script.StrokeIndex < 1)
            {
                script.Advance(Dt, Vector3.zero);
            }
            Assert.AreEqual(BoatSide.Left, script.Side);
            Assert.Less(script.BladeCenter.x, 0f);

            for (int i = 0; i < 30; i++)
            {
                script.Advance(Dt, Vector3.zero);
            }
            script.Stop();
            for (int i = 0; i < 200; i++)
            {
                script.Advance(Dt, Vector3.zero);
            }
            Assert.AreEqual(StrokeScript.Phase.Idle, script.CurrentPhase);
            Assert.Greater(TipY(script, g), 0.02f);
        }

        [Test]
        public void Trapezoid_RampsUpHoldsAndRampsDown()
        {
            Assert.AreEqual(0f, StrokeScript.Trapezoid(0f, 0.25f), 1e-6f);
            Assert.AreEqual(0.5f, StrokeScript.Trapezoid(0.125f, 0.25f), 1e-6f);
            Assert.AreEqual(1f, StrokeScript.Trapezoid(0.5f, 0.25f), 1e-6f);
            Assert.AreEqual(0.5f, StrokeScript.Trapezoid(0.875f, 0.25f), 1e-6f);
            Assert.AreEqual(0f, StrokeScript.Trapezoid(1f, 0.25f), 1e-6f);
        }
    }
}
