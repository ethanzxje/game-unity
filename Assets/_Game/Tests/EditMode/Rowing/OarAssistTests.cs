using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// Easy rowing (02-gameplay.md "Rowing", RowingStyle.Easy): the blade drops in on a push toward the bow and lifts
    /// when the hand slows or comes back; grip or trigger keeps it in; the course is held only while both oars push
    /// together.
    /// </summary>
    public sealed class OarAssistTests
    {
        private const float Dt = 1f / 72f;
        private const float PinHeight = 0.5f;

        private static OarGeometry Oar()
        {
            return new OarGeometry
            {
                Pin = new Vector3(0.66f, PinHeight, -0.45f), Side = 1f, Inboard = 0.4f, Outboard = 1.73f, BladeLength = 0.45f,
                BladeWidth = 0.155f, SweepMin = -1.05f, SweepMax = 1.05f, LiftMin = -0.56f, LiftMax = 0.21f,
            };
        }

        private static OarAssistParams Params()
        {
            return new OarAssistParams { DipRate = 0.25f, LiftRate = 0.075f, Depth = 0.15f, Clearance = 0.15f, Smoothing = 0.05f, StraightTolerance = 0.35f, GlideShare = 0.5f };
        }

        // Moves the hand at `rate` rad/s for `seconds`; returns the last lift.
        private static float Move(ref OarAssistState s, ref float sweep, float rate, float seconds, bool hold = false)
        {
            float lift = 0f;
            OarGeometry g = Oar();
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                sweep += rate * Dt;
                lift = OarAssist.Step(ref s, g, PinHeight, sweep, hold, Dt, Params());
            }
            return lift;
        }

        private static float BladeCentreHeight(float lift)
        {
            OarGeometry g = Oar();
            return OarMath.OutboardPoint(g, g.BladeCenter, 0f, lift).y;
        }

        [Test]
        public void Step_HandStill_BladeOutAboveTheWater()
        {
            var s = default(OarAssistState);
            float sweep = 0f;

            float lift = Move(ref s, ref sweep, 0f, 0.5f);

            Assert.IsFalse(s.BladeIn);
            Assert.Greater(BladeCentreHeight(lift), 0.1f, "blade carried clear of the water");
        }

        [Test]
        public void Step_PushTowardTheBow_BladeDropsToItsDepth()
        {
            var s = default(OarAssistState);
            float sweep = -0.5f;

            float lift = Move(ref s, ref sweep, 1.0f, 0.3f);

            Assert.IsTrue(s.BladeIn);
            Assert.AreEqual(-0.15f, BladeCentreHeight(lift), 0.005f, "blade centre 0.15 m under the water");
        }

        [Test]
        public void Step_PushThenBringBack_BladeLiftsOut()
        {
            var s = default(OarAssistState);
            float sweep = -0.5f;
            Move(ref s, ref sweep, 1.0f, 0.5f);

            Move(ref s, ref sweep, -1.0f, 0.3f);

            Assert.IsFalse(s.BladeIn);
        }

        [Test]
        public void Step_PushEndsHandStops_BladeLiftsOut_NoDragBrake()
        {
            var s = default(OarAssistState);
            float sweep = -0.5f;
            Move(ref s, ref sweep, 1.0f, 0.5f);

            Move(ref s, ref sweep, 0f, 0.4f);

            Assert.IsFalse(s.BladeIn, "a blade left in the water of a moving boat would brake it");
        }

        [Test]
        public void Step_HoldWhilePullingBack_BladeIn()
        {
            var s = default(OarAssistState);
            float sweep = 0.5f;

            Move(ref s, ref sweep, -1.0f, 0.4f, hold: true);

            Assert.IsTrue(s.BladeIn, "grip / trigger held + pull = back up");
        }

        [Test]
        public void Step_HoldAndHandMovesTowardTheBow_BladeOut_ThenInAgainOnThePull()
        {
            var s = default(OarAssistState);
            float sweep = 0.5f;
            Move(ref s, ref sweep, -1.0f, 0.4f, hold: true);

            Move(ref s, ref sweep, 1.0f, 0.4f, hold: true);
            Assert.IsFalse(s.BladeIn, "reverse recovery: the blade is out while the hand goes forward, so no forward stroke");

            Move(ref s, ref sweep, -1.0f, 0.3f, hold: true);
            Assert.IsTrue(s.BladeIn, "next reverse pull");
        }

        [Test]
        public void Step_HoldWithTheHandStill_BladeIn_Brake()
        {
            var s = default(OarAssistState);
            float sweep = 0.2f;

            Move(ref s, ref sweep, 0f, 0.2f, hold: true);

            Assert.IsTrue(s.BladeIn, "hold + still hands = brake");
        }

        [Test]
        public void Step_ReleaseTheButtonWhileTheHandMovesForward_NoCatchUntilTheNextPush()
        {
            var s = default(OarAssistState);
            float sweep = 0.5f;
            Move(ref s, ref sweep, -1.0f, 0.4f, hold: true);
            Move(ref s, ref sweep, 1.0f, 0.2f, hold: true);

            // Released in the middle of the forward hand motion: that motion must not become a stroke.
            Move(ref s, ref sweep, 1.0f, 0.3f);
            Assert.IsFalse(s.BladeIn, "mode change resets the dip: no spurious catch");

            Move(ref s, ref sweep, 0f, 0.3f);
            Move(ref s, ref sweep, 1.0f, 0.3f);
            Assert.IsTrue(s.BladeIn, "the next real push rows again");
        }

        [Test]
        public void Step_PressTheButtonWhilePushing_BladeComesOut()
        {
            var s = default(OarAssistState);
            float sweep = -0.5f;
            Move(ref s, ref sweep, 1.0f, 0.3f);
            Assert.IsTrue(s.BladeIn);

            Move(ref s, ref sweep, 1.0f, 0.1f, hold: true);

            Assert.IsFalse(s.BladeIn, "reverse mode: a hand moving toward the bow has its blade out");
        }

        [Test]
        public void EntryRamp_RisesEvenlyToOne_ZeroSecondsMeansNoRamp()
        {
            Assert.AreEqual(0.5f, OarAssist.EntryRamp(0.05f, 0.1f), 1e-6f);
            Assert.AreEqual(1f, OarAssist.EntryRamp(0.3f, 0.1f), 1e-6f);
            Assert.AreEqual(0f, OarAssist.EntryRamp(0f, 0.1f), 1e-6f);
            Assert.AreEqual(1f, OarAssist.EntryRamp(0f, 0f), 1e-6f);
        }

        [Test]
        public void ReverseLimit_FullUnderTheFadeBand_ZeroAtTheCap()
        {
            Assert.AreEqual(1f, OarAssist.ReverseLimit(0.5f, 1f, 0.25f), 1e-6f);
            Assert.AreEqual(0.5f, OarAssist.ReverseLimit(0.875f, 1f, 0.25f), 1e-5f);
            Assert.AreEqual(0f, OarAssist.ReverseLimit(1.2f, 1f, 0.25f), 1e-6f);
        }

        [Test]
        public void GripAtSpeed_FullUnderTheFadeBand_GoneAtTheTopSpeed()
        {
            // 07-comfort.md: max boat speed 2.5 m/s, reached by the water and not by the limiter — the easy-rowing
            // water grip fades out under the top speed (OarTuning.assistTopSpeed 2.4, fade 0.5).
            Assert.AreEqual(0.85f, OarAssist.GripAtSpeed(0.85f, 1.5f, 2.4f, 0.5f), 1e-6f, "cruise: full grip");
            Assert.AreEqual(0.425f, OarAssist.GripAtSpeed(0.85f, 2.15f, 2.4f, 0.5f), 1e-5f, "half way through the band");
            Assert.AreEqual(0f, OarAssist.GripAtSpeed(0.85f, 2.4f, 2.4f, 0.5f), 1e-6f, "top speed: real water");
            Assert.AreEqual(0f, OarAssist.GripAtSpeed(0.85f, 3f, 2.4f, 0.5f), 1e-6f);
            Assert.AreEqual(0f, OarAssist.GripAtSpeed(0.85f, 2.5f, 2.4f, 0f), 1e-6f, "no NaN with a zero band");
        }

        [Test]
        public void StraightFactor_BothPullInReverse_CourseHeld()
        {
            var pulling = new OarAssistState { BladeIn = true, Rate = -1f, Reverse = true };
            var pushing = new OarAssistState { BladeIn = true, Rate = 1f };

            Assert.AreEqual(1f, OarAssist.StraightFactor(pulling, pulling, Params()), 1e-5f, "backing up straight");
            Assert.AreEqual(0f, OarAssist.StraightFactor(pulling, pushing, Params()), 1e-5f, "pivot: never resisted");
        }

        [Test]
        public void Step_TrackingJitterBelowTheDipSpeed_DoesNotDipTheBlade()
        {
            var s = default(OarAssistState);
            OarGeometry g = Oar();
            // ± 1 mm of hand noise on a 0.4 m handle, alternating every step.
            for (int i = 0; i < 144; i++)
            {
                OarAssist.Step(ref s, g, PinHeight, (i % 2 == 0 ? 1f : -1f) * 0.001f / 0.4f, false, Dt, Params());
                Assert.IsFalse(s.BladeIn, "step " + i);
            }
        }

        [Test]
        public void Step_NaNHandSweep_KeepsState()
        {
            var s = default(OarAssistState);
            float sweep = -0.5f;
            Move(ref s, ref sweep, 1.0f, 0.3f);

            float lift = OarAssist.Step(ref s, Oar(), PinHeight, float.NaN, false, Dt, Params());

            Assert.IsFalse(float.IsNaN(lift));
            Assert.IsFalse(float.IsNaN(s.Rate));
        }

        [Test]
        public void StraightFactor_BothPushingAlike_Full_OneOarOrOpposite_Zero()
        {
            var pushing = new OarAssistState { BladeIn = true, Rate = 1.0f };
            var slower = new OarAssistState { BladeIn = true, Rate = 0.8f };
            var muchSlower = new OarAssistState { BladeIn = true, Rate = 0.25f };
            var back = new OarAssistState { BladeIn = true, Rate = -1.0f };
            var outOfWater = new OarAssistState { BladeIn = false, Rate = 1.0f };

            Assert.AreEqual(1f, OarAssist.StraightFactor(pushing, pushing, Params()), 1e-5f);
            Assert.AreEqual(1f, OarAssist.StraightFactor(pushing, slower, Params()), 1e-5f, "20 % apart: inside the tolerance");
            Assert.AreEqual(0f, OarAssist.StraightFactor(pushing, muchSlower, Params()), 1e-5f, "a clear difference steers");
            Assert.AreEqual(0f, OarAssist.StraightFactor(pushing, back, Params()), 1e-5f, "pivot is never resisted");
            Assert.AreEqual(0f, OarAssist.StraightFactor(pushing, outOfWater, Params()), 1e-5f, "one oar alone turns freely");
        }

        [Test]
        public void StraightFactor_BothBladesOut_GlideShare()
        {
            var gliding = new OarAssistState { BladeIn = false, Rate = -0.5f };

            Assert.AreEqual(0.5f, OarAssist.StraightFactor(gliding, gliding, Params()), 1e-5f, "the boat keeps its heading between pushes");
        }

        [Test]
        public void SweepForHand_FollowsTheHandForeAndAftOnly_WhereverItIsSideways()
        {
            OarGeometry g = Oar();
            var near = new Vector3(0.3f, 0.5f, g.Pin.z + 0.2f);
            var wideAndHigh = new Vector3(-0.1f, 0.9f, g.Pin.z + 0.2f);

            float a = OarAssist.SweepForHand(g, near, 0f);
            float b = OarAssist.SweepForHand(g, wideAndHigh, 0f);

            Assert.AreEqual(a, b, 1e-6f);
            Assert.AreEqual(g.Pin.z + 0.2f, OarMath.HandlePoint(g, a, 0f).z, 1e-4f, "the handle is as far forward as the hand");
            Assert.AreEqual(g.SweepMax, OarAssist.SweepForHand(g, new Vector3(0f, 0f, 5f), 0f), 1e-6f, "clamped at the limit");
            Assert.AreEqual(0.3f, OarAssist.SweepForHand(g, new Vector3(0f, 0f, float.NaN), 0.3f), "NaN keeps the last sweep");
        }
    }
}
