using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// The mirror's two-axis mount (02-gameplay.md §5 step 3, playtest 2026-12-18 "very hard to rotate"). Geometry of
    /// the built LampRoom, measured 2026-12-18: mirror centre (−0.415, 1.100, 0.932), wick (0, 1.86, 0), sunlight
    /// travelling (0.976, −0.216, 0), start normal bearing −135° / elevation 0°, rim radius 0.135 m.
    /// </summary>
    public sealed class MirrorGimbalTests
    {
        private static readonly Vector3 Mirror = new Vector3(-0.415f, 1.100f, 0.932f);
        private static readonly Vector3 Wick = new Vector3(0f, 1.86f, 0f);
        private static readonly Vector3 SunTravel = new Vector3(0.976f, -0.216f, 0f).normalized;
        private const float Rim = 0.135f;
        private const float Dt = 1f / 72f;

        private PuzzleTuning tuning;

        [SetUp]
        public void SetUp()
        {
            tuning = ScriptableObject.CreateInstance<PuzzleTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(tuning);
        }

        private MirrorGimbal NewGimbal(float startYaw = -135f, float startPitch = 0f)
        {
            return new MirrorGimbal(tuning.MirrorMount(Rim), MirrorGimbal.YawOf(-SunTravel), MirrorGimbal.NormalOf(startYaw, startPitch));
        }

        private static Vector3 WickNormal => ((Wick - Mirror).normalized - SunTravel).normalized;

        /// <summary>World offset from the mirror centre of a rim point (local x right, y up) at a mount pose.</summary>
        private static Vector3 RimPoint(float yaw, float pitch, Vector3 local)
        {
            return MirrorGimbal.RotationOf(yaw, pitch) * local;
        }

        private static readonly Vector3 Top = new Vector3(0f, Rim, 0f);
        private static readonly Vector3 Side = new Vector3(Rim, 0f, 0f);

        /// <summary>The fine-aim zone the controller sets: 30 cm around the wick, seen from the mirror, in mirror degrees.</summary>
        private void FocusOnWick(MirrorGimbal g)
        {
            float radius = Mathf.Atan(tuning.mirrorPrecisionRadius / Vector3.Distance(Mirror, Wick)) * Mathf.Rad2Deg * 0.5f;
            g.SetFocus(WickNormal, radius, tuning.mirrorPrecisionScale);
        }

        [Test]
        public void Rotation_AnyPose_HasNoRoll_AndFacesTheNormal()
        {
            MirrorGimbal g = NewGimbal(-120f, 35f);
            Assert.Less(Vector3.Angle(g.Rotation * Vector3.forward, MirrorGimbal.NormalOf(-120f, 35f)), 0.01f);
            Assert.AreEqual(0f, (g.Rotation * Vector3.right).y, 1e-5f, "the head's horizontal axis stays level: roll 0");
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void Drag_UprightRimSideways_TurnsWithoutTilt(float end)
        {
            MirrorGimbal g = NewGimbal();
            Vector3 start = Top * end;
            g.Begin(start);
            Vector3 right = g.Rotation * Vector3.right;
            for (int i = 1; i <= 10; i++)
            {
                g.Drag(start + right * (0.004f * i));
            }
            Assert.That(g.TargetYaw, Is.InRange(-144f, -143f));
            Assert.AreEqual(0f, g.TargetPitch, 0.01f);
        }

        [Test]
        public void Drag_TopOfRimPushedBack_TiltsAtReducedSensitivity()
        {
            MirrorGimbal g = NewGimbal();
            g.Begin(RimPoint(-135f, 0f, Top));
            // A rigid rim: where its top goes when the head tilts 20° up.
            for (int i = 1; i <= 20; i++)
            {
                g.Drag(RimPoint(-135f, i, Top));
            }
            Assert.AreEqual(11f, g.TargetPitch, 0.3f);
            Assert.AreEqual(-135f, g.TargetYaw, 0.3f);
        }

        [Test]
        public void Drag_BottomOfRimPulledForward_AlsoTiltsTheFaceUp()
        {
            MirrorGimbal g = NewGimbal();
            g.Begin(RimPoint(-135f, 0f, -Top));
            for (int i = 1; i <= 20; i++)
            {
                g.Drag(RimPoint(-135f, i, -Top));
            }
            Assert.AreEqual(11f, g.TargetPitch, 0.3f);
        }

        [Test]
        public void Drag_SideOfRimSwungAroundTheStand_TurnsAtReducedSensitivity()
        {
            MirrorGimbal g = NewGimbal();
            g.Begin(RimPoint(-135f, 0f, Side));
            for (int i = 1; i <= 15; i++)
            {
                g.Drag(RimPoint(-135f - i, 0f, Side) );
            }
            Assert.AreEqual(-143.25f, g.TargetYaw, 0.3f);
            Assert.AreEqual(0f, g.TargetPitch, 0.3f);
        }

        [Test]
        public void Drag_SideOfRimLifted_TiltsTheFaceUp()
        {
            // A side grab sits on the tilt axis; the hand's height is its tilt lever, so lifting the hand still tilts.
            MirrorGimbal g = NewGimbal();
            Vector3 hand = RimPoint(-135f, 0f, Side);
            g.Begin(hand);
            for (int i = 1; i <= 10; i++)
            {
                g.Drag(hand + Vector3.up * (0.005f * i));
            }
            Assert.AreEqual(11.75f, g.TargetPitch, 0.1f, "5 cm up on the longer lever");
            Assert.AreEqual(-135f, g.TargetYaw, 0.1f);
        }

        [Test]
        public void Begin_AnywhereOnTheRim_DoesNotMoveTheMirror()
        {
            foreach (Vector3 local in new[] { Top, -Top, Side, -Side, new Vector3(0.095f, 0.095f, 0.05f), new Vector3(-0.12f, 0.06f, -0.03f) })
            {
                MirrorGimbal g = NewGimbal(-120f, 20f);
                FocusOnWick(g);
                Vector3 hand = RimPoint(-120f, 20f, local);
                g.Begin(hand);
                g.Drag(hand);
                g.Step(Dt);
                Assert.AreEqual(-120f, g.Yaw, 0.01f, local.ToString());
                Assert.AreEqual(20f, g.Pitch, 0.01f, local.ToString());
            }
        }

        [TestCase(3f)]
        [TestCase(6f)]
        [TestCase(10f)]
        public void Begin_InsideTheFineAimZone_DoesNotMoveTheMirror(float degreesFromWickPose)
        {
            // The zone eases the hand's pose toward the wick pose; taking the rim there must undo that exactly.
            float yaw = MirrorGimbal.YawOf(WickNormal) + degreesFromWickPose * 0.6f;
            float pitch = MirrorGimbal.PitchOf(WickNormal) - degreesFromWickPose * 0.8f;
            foreach (Vector3 local in new[] { Top, Side })
            {
                MirrorGimbal g = NewGimbal(yaw, pitch);
                FocusOnWick(g);
                Vector3 hand = RimPoint(yaw, pitch, local);
                g.Begin(hand);
                for (int i = 0; i < 10; i++)
                {
                    g.Drag(hand);
                    g.Step(Dt);
                }
                Assert.AreEqual(yaw, g.Yaw, 0.02f, local.ToString());
                Assert.AreEqual(pitch, g.Pitch, 0.02f, local.ToString());
            }
        }

        [Test]
        public void Regrab_ElsewhereOnTheRim_KeepsTheAngle_AndALongPauseTurnsOneStepAtMost()
        {
            MirrorGimbal g = NewGimbal();
            FocusOnWick(g);
            g.Begin(RimPoint(-135f, 0f, Top));
            for (int i = 1; i <= 25; i++)
            {
                g.Drag(g.HandFor(-135f, i));
                g.Step(Dt);
            }
            for (int i = 0; i < 72; i++)
            {
                g.Step(Dt); // released: it settles and stays
            }
            float yaw = g.Yaw;
            float pitch = g.Pitch;
            Assert.AreEqual(25f, pitch, 0.5f);
            Vector3 side = RimPoint(yaw, pitch, Side);
            g.Begin(side);
            g.Drag(side);
            g.Step(Dt);
            Assert.AreEqual(yaw, g.Yaw, 0.02f);
            Assert.AreEqual(pitch, g.Pitch, 0.02f);
            // After a pause the hand is somewhere else entirely: one sample never turns more than the step limit.
            g.Drag(g.HandFor(yaw - 40f, pitch + 30f));
            Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(yaw, g.TargetYaw)), MirrorGimbal.MaxStepDegrees + 1e-3f);
            Assert.LessOrEqual(Mathf.Abs(g.TargetPitch - pitch), MirrorGimbal.MaxStepDegrees + 1e-3f);
        }

        [Test]
        public void Drag_HandStaysPut_WristTwistHasNoEffect()
        {
            // The mount reads the hand's position only (Drag takes no rotation): a hand that only twists moves nothing.
            MirrorGimbal g = NewGimbal();
            Vector3 hand = RimPoint(-135f, 0f, new Vector3(0.095f, 0.095f, 0f));
            g.Begin(hand);
            for (int i = 0; i < 72; i++)
            {
                g.Drag(hand);
                g.Step(Dt);
            }
            Assert.AreEqual(-135f, g.Yaw, 1e-3f);
            Assert.AreEqual(0f, g.Pitch, 1e-3f);
        }

        [Test]
        public void Drag_PastTheLimits_StopsAtThem_AndTheFaceNeverTurnsItsBackToTheSun()
        {
            float worst = 1f;
            foreach (Vector3 local in new[] { Top, Side })
            {
                MirrorGimbal g = NewGimbal();
                g.Begin(RimPoint(-135f, 0f, local));
                // Swing the hand far round the stand each way while pumping it far up and down.
                for (int i = 1; i <= 1440; i++)
                {
                    float yaw = -135f + 160f * Mathf.Sin(i * 0.011f);
                    float pitch = 80f * Mathf.Sin(i * 0.05f);
                    g.Drag(g.HandFor(yaw, pitch));
                    g.Step(Dt);
                    Assert.That(g.Pitch, Is.InRange(tuning.mirrorPitchMin - 1e-3f, tuning.mirrorPitchMax + 1e-3f));
                    Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(g.SunYaw, g.Yaw)), tuning.mirrorYawHalfRange + 1e-3f);
                    worst = Mathf.Min(worst, Vector3.Dot(g.Normal, -SunTravel));
                }
            }
            Assert.Greater(worst, 0.15f, "sunlight always reaches the mirror's face (the spot never disappears)");
        }

        [Test]
        public void Limits_EveryCorner_FacesTheSun()
        {
            float sunYaw = MirrorGimbal.YawOf(-SunTravel);
            foreach (float yaw in new[] { sunYaw - tuning.mirrorYawHalfRange, sunYaw + tuning.mirrorYawHalfRange })
            {
                foreach (float pitch in new[] { tuning.mirrorPitchMin, tuning.mirrorPitchMax })
                {
                    Assert.Greater(Vector3.Dot(MirrorGimbal.NormalOf(yaw, pitch), -SunTravel), 0.15f, $"yaw {yaw} pitch {pitch}");
                }
            }
        }

        [Test]
        public void Limits_WickPose_HasFifteenDegreesOfMarginOnEveryLimit()
        {
            // Acceptance (2026-12-18): the pose that hits the wick sits inside the limits with >= 15° to spare.
            float yaw = MirrorGimbal.YawOf(WickNormal);
            float pitch = MirrorGimbal.PitchOf(WickNormal);
            float sunYaw = MirrorGimbal.YawOf(-SunTravel);
            Assert.GreaterOrEqual(tuning.mirrorPitchMax - pitch, 15f, "pitch up");
            Assert.GreaterOrEqual(pitch - tuning.mirrorPitchMin, 15f, "pitch down");
            Assert.GreaterOrEqual(tuning.mirrorYawHalfRange - Mathf.Abs(Mathf.DeltaAngle(sunYaw, yaw)), 15f, "yaw");
        }

        [TestCase(1f / 36f)]
        [TestCase(1f / 72f)]
        [TestCase(1f / 120f)]
        public void Step_AnyFrameRate_CoversSixtyThreePercentInOneTimeConstant(float dt)
        {
            // Acceptance: frame-rate-independent smoothing, time constant 0.08 s.
            MirrorGimbal g = NewGimbal();
            g.Begin(RimPoint(-135f, 0f, Top));
            for (int i = 1; i <= 30; i++)
            {
                g.Drag(RimPoint(-135f, i, Top));
            }
            float target = g.TargetPitch;
            Assert.AreEqual(16.5f, target, 0.5f);
            int steps = Mathf.RoundToInt(tuning.mirrorSmoothSeconds / dt);
            for (int i = 0; i < steps; i++)
            {
                g.Step(dt);
            }
            float expected = target * (1f - Mathf.Exp(-steps * dt / tuning.mirrorSmoothSeconds));
            Assert.AreEqual(expected, g.Pitch, 0.01f);
            Assert.That(g.Pitch / target, Is.InRange(0.55f, 0.70f));
        }

        [Test]
        public void Focus_NearTheWickPose_HalvesTheSensitivity_AndIsContinuous()
        {
            // Acceptance: within 30 cm of the wick the mirror turns half as far as the hand asks.
            float wickYaw = MirrorGimbal.YawOf(WickNormal);
            float wickPitch = MirrorGimbal.PitchOf(WickNormal);
            MirrorGimbal g = NewGimbal(wickYaw, wickPitch);
            FocusOnWick(g);
            g.Begin(RimPoint(wickYaw, wickPitch, Top));
            g.Drag(g.HandFor(wickYaw, wickPitch + 2f));
            Assert.AreEqual(wickPitch + 1f, g.TargetPitch, 0.1f, "2° of lever, 1° of mirror");
            float last = g.TargetPitch;
            for (float hand = 2.25f; hand <= 16f; hand += 0.25f)
            {
                g.Drag(g.HandFor(wickYaw, wickPitch + hand));
                Assert.That(g.TargetPitch - last, Is.InRange(0f, 0.5f), "no jump leaving the zone");
                last = g.TargetPitch;
            }
            Assert.AreEqual(wickPitch + 16f, g.TargetPitch, 0.3f, "normal lever response outside the zone");
        }

        [Test]
        public void Drag_OneTrackingJump_TurnsAtMostTheStepLimit()
        {
            MirrorGimbal g = NewGimbal();
            g.Begin(RimPoint(-135f, 0f, Top));
            g.Drag(RimPoint(-135f, 50f, Top));
            Assert.LessOrEqual(g.TargetPitch, MirrorGimbal.MaxStepDegrees + 1e-3f);
        }

        [Test]
        public void Drag_HandOnTheAxis_OneCentimetreOfNoiseBarelyTurnsTheYoke()
        {
            // The top of an upright rim is on the yaw axis: tracking noise there must not spin the yoke.
            MirrorGimbal g = NewGimbal();
            g.Begin(RimPoint(-135f, 0f, Top));
            g.Drag(RimPoint(-135f, 0f, Top) + new Vector3(0.01f, 0f, 0f));
            g.Drag(RimPoint(-135f, 0f, Top) + new Vector3(0f, 0f, 0.01f));
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(-135f, g.TargetYaw)), 2f);
        }

        /// <summary>
        /// A player model: the hand holds the rim at <paramref name="grab"/> (mirror frame), steers by watching the
        /// mirror (it moves the rim point it holds toward where that point is at the pose that hits the wick, at up to 60°/s) and
        /// shakes ±1 cm on every axis every frame. Returns the time at which the spot has stayed within the hit radius
        /// for the dwell, or −1.
        /// </summary>
        private float SolveWithNoisyHand(int seed, Vector3 grab, float seconds, out float worstFacing, bool originalLever = false)
        {
            var random = new System.Random(seed);
            var settings = tuning.MirrorMount(Rim);
            if (originalLever) settings.LeverRadius = Rim;
            var g = new MirrorGimbal(settings, MirrorGimbal.YawOf(-SunTravel), MirrorGimbal.NormalOf(-135f, 0f));
            FocusOnWick(g);
            float handYaw = -135f;
            float handPitch = 0f;
            float wantYaw = MirrorGimbal.YawOf(WickNormal);
            float wantPitch = MirrorGimbal.PitchOf(WickNormal);
            g.Begin(RimPoint(handYaw, handPitch, grab));
            float dwell = 0f;
            worstFacing = 1f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                float maxStep = 60f * Dt;
                handYaw += Mathf.Clamp(Mathf.DeltaAngle(g.Yaw, wantYaw) * 4f * Dt, -maxStep, maxStep);
                handPitch += Mathf.Clamp((wantPitch - g.Pitch) * 4f * Dt, -maxStep, maxStep);
                var noise = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * 0.02f;
                g.Drag(g.HandFor(handYaw, handPitch) + noise);
                g.Step(Dt);
                worstFacing = Mathf.Min(worstFacing, Vector3.Dot(g.Normal, -SunTravel));
                float miss = MirrorAim.SpotDistance(Mirror, g.Normal, SunTravel, Wick);
                dwell = miss <= tuning.mirrorHitRadius ? dwell + Dt : 0f;
                if (dwell >= tuning.mirrorDwellSeconds)
                {
                    return t + Dt;
                }
            }
            return -1f;
        }

        private static readonly Vector3[] Grabs =
        {
            new Vector3(0f, Rim, 0f), new Vector3(0f, -Rim, 0f), new Vector3(Rim, 0f, 0f), new Vector3(-Rim, 0f, 0f),
            new Vector3(0.095f, 0.095f, 0f), new Vector3(-0.095f, 0.095f, 0.05f), new Vector3(0.11f, -0.08f, 0.03f),
        };

        [Test]
        public void NoisyHandOnTheRim_FromTheStartPose_HoldsTheSpotOnTheWickWithinTenSeconds([Values(1, 7, 2026, 31, 99)] int seed,
            [NUnit.Framework.Range(0, 6)] int grab)
        {
            // Acceptance (2026-12-18): ±1 cm of hand noise, start pose, spot on the wick for the dwell within 10 s.
            float solved = SolveWithNoisyHand(seed, Grabs[grab], 10f, out float worstFacing);
            Assert.Greater(solved, 0f, "the wick must catch within 10 s");
            Assert.Greater(worstFacing, 0.15f, "the spot never disappears");
        }

        [Test]
        public void OldSwivelFeel_NoSmoothingNoFineAimSevenCentimetres_FailsTheSameHand()
        {
            // Step 0 baseline (before 2026-12-18): raw 1:1 turn, no smoothing, 7 cm hit radius. The same shaking hand
            // cannot hold the spot for 2 s, which is what the playtest reported.
            tuning.mirrorSmoothSeconds = 0f;
            tuning.mirrorPrecisionScale = 1f;
            tuning.mirrorHitRadius = 0.07f;
            tuning.mirrorDwellSeconds = 2f;
            Assert.Less(SolveWithNoisyHand(1, Grabs[0], 10f, out _, originalLever: true), 0f);
        }
    }
}
