using System.Diagnostics;
using System.Globalization;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// The scripted rowing scenarios of 02-gameplay.md "Rowing" (scenario table) and the comfort limits of
    /// 07-comfort.md, each run on a fresh <see cref="RowingScenarioRig"/>. Every check appends one line
    /// <c>SCENARIO &lt;name&gt; value=… band=… PASS|FAIL</c> and returns whether all its rows passed. Used by the
    /// PlayMode acceptance tests and by the editor tuning run, so both read the same numbers.
    /// </summary>
    public static class RowingScenarios
    {
        /// <summary>Fixed step of the game (08-architecture.md).</summary>
        public const float Dt = 1f / 72f;

        // Bands: 02-gameplay.md "Numbers" + scenario table; 07-comfort.md "Limits".
        public const float MaxSpeed = 2.5f;
        public const float MaxAcceleration = 1.5f;
        public const float MaxYawRate = 30f;
        public const float MaxRoll = 2f;

        /// <summary>Draft at rest of the hull proxy with 80 + 75 kg and the oars, m (02-gameplay.md "Measured"); band ± 0.02.</summary>
        public const float RestDraftMeters = 0.10f;

        /// <summary>Hand → handle separation limits, m (02-gameplay.md Numbers; 07-comfort.md ghost hand at 30 mm).</summary>
        public const float NormalSeparation = 0.030f;
        public const float HardSeparation = 0.060f;

        /// <summary>Oar pin drift limit, m.</summary>
        public const float MaxPinDrift = 0.005f;

        /// <summary>Bow ahead of the hull origin, m (RowBoatEdit1 stem tip).</summary>
        public const float BowAhead = 1.82f;

        /// <summary>Append one result line; true when <paramref name="value"/> is inside [min, max].</summary>
        public static bool Check(StringBuilder log, string name, float value, float min, float max, string unit)
        {
            bool pass = !float.IsNaN(value) && value >= min && value <= max;
            log.Append("SCENARIO ").Append(name).Append(" value=")
                .Append(value.ToString("F3", CultureInfo.InvariantCulture)).Append(' ').Append(unit).Append(" band=");
            if (float.IsNegativeInfinity(min))
            {
                log.Append("<= ").Append(max.ToString("G4", CultureInfo.InvariantCulture));
            }
            else
            {
                log.Append(min.ToString("G4", CultureInfo.InvariantCulture)).Append("..")
                    .Append(max.ToString("G4", CultureInfo.InvariantCulture));
            }
            log.Append(pass ? " PASS" : " FAIL").Append('\n');
            return pass;
        }

        private static bool AtMost(StringBuilder log, string name, float value, float max, string unit)
        {
            return Check(log, name, value, float.NegativeInfinity, max, unit);
        }

        private static bool Comfort(StringBuilder log, string prefix, RowingScenarioRig rig, bool roll)
        {
            bool ok = AtMost(log, prefix + ".comfort_accel", rig.MaxAcceleration, MaxAcceleration, "m/s2");
            ok &= AtMost(log, prefix + ".comfort_yaw", rig.MaxAbsYawRate, MaxYawRate, "deg/s");
            if (roll)
            {
                ok &= AtMost(log, prefix + ".roll", rig.MaxAbsRoll, MaxRoll, "deg");
            }
            ok &= AtMost(log, prefix + ".limiter_clamps", rig.Boat.LimitClampCount, 0f, "steps");
            return ok;
        }

        /// <summary>Let the boat settle on the water with nobody rowing.</summary>
        public static void Settle(RowingScenarioRig rig, float seconds = 3f, float dt = Dt)
        {
            rig.Run(seconds, dt);
            rig.ResetStatistics();
            rig.Oars.ResetStatistics();
        }

        private static bool Oars(StringBuilder log, string prefix, RowingScenarioRig rig, float separation)
        {
            bool ok = AtMost(log, prefix + ".hand_separation", rig.Oars.MaxSeparation * 1000f, separation * 1000f, "mm");
            ok &= AtMost(log, prefix + ".pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            return ok;
        }

        /// <summary>Draft at rest in its band; no drift or spin at rest.</summary>
        public static bool RestDraft(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig, 4f);
            rig.Run(2f, Dt);
            bool ok = Check(log, "rest.draft", rig.Boat.LastHull.Draft, RestDraftMeters - 0.02f, RestDraftMeters + 0.02f, "m");
            ok &= AtMost(log, "rest.drift_speed", rig.MaxSpeed, 0.005f, "m/s");
            ok &= AtMost(log, "rest.spin", rig.MaxAbsYawRate, 0.05f, "deg/s");
            ok &= AtMost(log, "rest.roll", rig.MaxAbsRoll, 0.2f, "deg");
            ok &= AtMost(log, "rest.pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            return ok;
        }

        /// <summary>
        /// At rest on the real waves (no strokes) for <paramref name="seconds"/>: the hull follows the orbital motion,
        /// so speed and yaw rate oscillate; the scenario prints the peaks and the net drift (position and heading
        /// change after the first 10 s / time) and checks the at-rest band of 02-gameplay.md (peak speed ≤ 0.05 m/s, peak
        /// yaw rate ≤ 2 °/s, net drift ≤ 0.02 m/s after the first 10 s).
        /// </summary>
        public static bool RestOnWaves(RowingScenarioRig rig, StringBuilder log, WaterQuery water, float seconds)
        {
            rig.Water = water;
            Rigidbody body = rig.Boat.Body;
            int n = Mathf.RoundToInt(seconds / Dt);
            Vector3 start = body.position;
            float at5Speed = 0f, at5Yaw = 0f;
            float lateSpeed = 0f, lateYaw = 0f, lateRoll = 0f, latePitch = 0f;
            Vector3 lateStart = start;
            float lateHeading = 0f;
            int settle = Mathf.RoundToInt(10f / Dt);
            for (int i = 0; i < n; i++)
            {
                rig.Step(Dt);
                if (i == Mathf.RoundToInt(5f / Dt))
                {
                    at5Speed = rig.Boat.Speed;
                    at5Yaw = rig.Boat.YawRate;
                }
                if (i == settle)
                {
                    lateStart = body.position;
                    lateHeading = rig.HeadingChange;
                }
                if (i > settle)
                {
                    lateSpeed = Mathf.Max(lateSpeed, rig.Boat.Speed);
                    lateYaw = Mathf.Max(lateYaw, Mathf.Abs(rig.Boat.YawRate));
                    lateRoll = Mathf.Max(lateRoll, Mathf.Abs(rig.Boat.Roll));
                    latePitch = Mathf.Max(latePitch, Mathf.Abs(rig.Boat.Pitch));
                }
            }
            float lateSeconds = (n - settle) * Dt;
            Vector3 d = body.position - lateStart;
            float drift = Mathf.Sqrt(d.x * d.x + d.z * d.z) / lateSeconds;
            float turn = (rig.HeadingChange - lateHeading) / lateSeconds;
            CultureInfo c = CultureInfo.InvariantCulture;
            log.Append("INFO rest_waves.at_5s speed=").Append(at5Speed.ToString("F4", c)).Append(" m/s yaw=")
                .Append(at5Yaw.ToString("F3", c)).Append(" deg/s\n");
            log.Append("INFO rest_waves.whole_run peak_speed=").Append(rig.MaxSpeed.ToString("F4", c)).Append(" m/s peak_yaw=")
                .Append(rig.MaxAbsYawRate.ToString("F3", c)).Append(" deg/s\n");
            log.Append("INFO rest_waves.after_10s peak_speed=").Append(lateSpeed.ToString("F4", c)).Append(" m/s peak_yaw=")
                .Append(lateYaw.ToString("F3", c)).Append(" deg/s peak_roll=").Append(lateRoll.ToString("F3", c))
                .Append(" deg peak_pitch=").Append(latePitch.ToString("F3", c)).Append(" deg\n");
            log.Append("INFO rest_waves.net drift=").Append(drift.ToString("F4", c)).Append(" m/s turn=")
                .Append(turn.ToString("F3", c)).Append(" deg/s over ").Append(lateSeconds.ToString("F0", c)).Append(" s\n");
            bool ok = AtMost(log, "rest_waves.peak_speed_after_10s", lateSpeed, 0.05f, "m/s");
            ok &= AtMost(log, "rest_waves.peak_yaw_after_10s", lateYaw, 2f, "deg/s");
            ok &= AtMost(log, "rest_waves.net_drift", drift, 0.02f, "m/s");
            ok &= AtMost(log, "rest_waves.pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            ok &= AtMost(log, "rest_waves.limiter_clamps", rig.Boat.LimitClampCount, 0f, "steps");
            return ok;
        }

        /// <summary>1 normal double stroke from rest: +0.5–0.7 m/s.</summary>
        public static bool OneStroke(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(RowingStroke.Normal());
            float peakBlade = 0f;
            float driveSteps = 0f;
            while (rig.Script.StrokeIndex < 1 && rig.Steps < 400)
            {
                rig.Step(Dt);
                if (rig.Script.AnyBladeDriving)
                {
                    driveSteps++;
                }
                peakBlade = Mathf.Max(peakBlade, rig.Script.Slip(Hand.Right));
            }
            bool ok = Check(log, "one_stroke.speed_gain", rig.MaxForwardSpeed, 0.5f, 0.7f, "m/s");
            log.Append("INFO one_stroke.drive_time=").Append((driveSteps * Dt).ToString("F2", CultureInfo.InvariantCulture))
                .Append(" s blade_speed_through_water=").Append(peakBlade.ToString("F2", CultureInfo.InvariantCulture)).Append(" m/s\n");
            ok &= Oars(log, "one_stroke", rig, NormalSeparation);
            ok &= Comfort(log, "one_stroke", rig, true);
            return ok;
        }

        /// <summary>
        /// Both oars for <paramref name="seconds"/>. Normal: every stroke cycle from the 9th on averages 1.2–1.8 m/s,
        /// net yaw rate ≤ 3 °/s, hand separation ≤ 30 mm. Hard: speed never above 2.5 m/s, roll ≤ 2°, pin drift ≤ 5 mm,
        /// separation ≤ 60 mm. Returns the mean speed of the last 6 s in <paramref name="finalSpeed"/>.
        /// </summary>
        public static bool Both(RowingScenarioRig rig, StringBuilder log, RowingStrokeKind kind, float seconds,
            float dt, bool check, out float finalSpeed)
        {
            Settle(rig, 3f, dt);
            bool hard = kind == RowingStrokeKind.Hard;
            rig.Begin(hard ? RowingStroke.Hard() : RowingStroke.Normal());
            string name = hard ? "hard" : "normal";
            int steps = Mathf.RoundToInt(seconds / dt);
            int lastStroke = 0;
            float cycleSum = 0f;
            int cycleSteps = 0;
            float minCycle = float.PositiveInfinity, maxCycle = 0f;
            float headingAt8 = 0f;
            float timeAt8 = 0f;
            float tailSum = 0f;
            int tailSteps = 0;
            int tailStart = steps - Mathf.RoundToInt(6f / dt);
            for (int i = 0; i < steps; i++)
            {
                rig.Step(dt);
                float v = rig.Boat.ForwardSpeed;
                cycleSum += v;
                cycleSteps++;
                if (i >= tailStart)
                {
                    tailSum += v;
                    tailSteps++;
                }
                if (rig.Script.StrokeIndex != lastStroke)
                {
                    lastStroke = rig.Script.StrokeIndex;
                    if (lastStroke > 8)
                    {
                        float mean = cycleSum / cycleSteps;
                        minCycle = Mathf.Min(minCycle, mean);
                        maxCycle = Mathf.Max(maxCycle, mean);
                    }
                    else if (lastStroke == 8)
                    {
                        headingAt8 = rig.HeadingChange;
                        timeAt8 = rig.Time;
                    }
                    cycleSum = 0f;
                    cycleSteps = 0;
                }
            }
            finalSpeed = tailSteps > 0 ? tailSum / tailSteps : 0f;
            if (!check)
            {
                return true;
            }
            bool ok = true;
            if (!hard)
            {
                ok &= Check(log, name + ".cruise_min_after_8_strokes", minCycle, 1.2f, 1.8f, "m/s");
                ok &= Check(log, name + ".cruise_max_after_8_strokes", maxCycle, 1.2f, 1.8f, "m/s");
                float net = Mathf.Abs(rig.HeadingChange - headingAt8) / Mathf.Max(1e-3f, rig.Time - timeAt8);
                ok &= AtMost(log, name + ".net_yaw_rate", net, 3f, "deg/s");
            }
            ok &= AtMost(log, name + ".max_speed", rig.MaxSpeed, MaxSpeed, "m/s");
            ok &= Oars(log, name, rig, hard ? HardSeparation : NormalSeparation);
            log.Append("INFO ").Append(name).Append(".final_speed=")
                .Append(finalSpeed.ToString("F3", CultureInfo.InvariantCulture)).Append(" m/s strokes=").Append(lastStroke)
                .Append(" peak_yaw=").Append(rig.MaxAbsYawRate.ToString("F2", CultureInfo.InvariantCulture)).Append(" deg/s\n");
            ok &= Comfort(log, name, rig, true);
            return ok;
        }

        /// <summary>Normal strokes with one oar, 10 strokes: 15–25° of turn per stroke, away from the rowing side.</summary>
        public static bool OneOar(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(RowingStroke.OneOar(BoatSide.Right));
            while (rig.Script.StrokeIndex < 10 && rig.Steps < 2000)
            {
                rig.Step(Dt);
            }
            // Rowing the starboard oar turns the bow to port: heading change negative.
            bool ok = Check(log, "one_oar.turn_per_stroke", -rig.HeadingChange / 10f, 15f, 25f, "deg");
            ok &= Oars(log, "one_oar", rig, NormalSeparation);
            ok &= Comfort(log, "one_oar", rig, true);
            return ok;
        }

        /// <summary>Pivot (one oar pushes, the other pulls): 20–30 °/s, mean yaw rate while the blades drive, strokes 3–8.</summary>
        public static bool Pivot(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(RowingStroke.Pivot(BoatSide.Right));
            float sum = 0f;
            int n = 0;
            while (rig.Script.StrokeIndex < 8 && rig.Steps < 2000)
            {
                rig.Step(Dt);
                if (rig.Script.StrokeIndex >= 2 && rig.Script.AnyBladeDriving)
                {
                    sum += rig.Boat.YawRate;
                    n++;
                }
            }
            bool ok = Check(log, "pivot.yaw_rate", n > 0 ? sum / n : 0f, 20f, 30f, "deg/s");
            log.Append("INFO pivot.mean_yaw_rate_whole_cycle=")
                .Append((rig.HeadingChange / rig.Time).ToString("F2", CultureInfo.InvariantCulture)).Append(" deg/s drift_speed=")
                .Append(rig.MaxSpeed.ToString("F2", CultureInfo.InvariantCulture)).Append(" m/s\n");
            ok &= Oars(log, "pivot", rig, NormalSeparation);
            ok &= Comfort(log, "pivot", rig, true);
            return ok;
        }

        /// <summary>Stop at 1.5 m/s: 0.75 m/s after 2.5–4 s, 0.1 m/s after 8–12 s (blades out of the water).</summary>
        public static bool CoastDown(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(RowingStroke.Hard());
            while (rig.Boat.ForwardSpeed < 1.56f && rig.Steps < 72 * 40)
            {
                rig.Step(Dt);
            }
            rig.StopRowing();
            float t0 = -1f, half = -1f, slow = -1f;
            float previous = rig.Boat.ForwardSpeed;
            bool monotonic = true;
            for (int i = 0; i < 72 * 25 && slow < 0f; i++)
            {
                rig.Step(Dt);
                float v = rig.Boat.ForwardSpeed;
                if (t0 < 0f)
                {
                    if (v <= 1.5f && !rig.Script.AnyBladeWorking)
                    {
                        t0 = rig.Time;
                    }
                }
                else
                {
                    monotonic &= v <= previous + 0.01f;
                    if (half < 0f && v <= 0.75f)
                    {
                        half = rig.Time - t0;
                    }
                    if (v <= 0.1f)
                    {
                        slow = rig.Time - t0;
                    }
                }
                previous = v;
            }
            bool ok = Check(log, "coast.time_to_half", half, 2.5f, 4f, "s");
            ok &= Check(log, "coast.time_to_0.1", slow, 8f, 12f, "s");
            ok &= Check(log, "coast.monotonic", monotonic ? 1f : 0f, 1f, 1f, "bool");
            return ok;
        }

        /// <summary>Closed system: normal strokes with the blades held in the air change the boat speed by &lt; 0.02 m/s.</summary>
        public static bool ClosedSystem(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            RowingStroke air = RowingStroke.Normal();
            air.Depth = -0.3f;
            rig.Begin(air);
            while (rig.Script.StrokeIndex < 6 && rig.Steps < 1500)
            {
                rig.Step(Dt);
            }
            bool ok = AtMost(log, "closed_system.speed_change", rig.MaxSpeed, 0.02f, "m/s");
            ok &= AtMost(log, "closed_system.blade_submerged", Mathf.Max(rig.Left.Submerged, rig.Right.Submerged), 0f, "fraction");
            return ok;
        }

        /// <summary>Stability: released from 10° of roll, the boat is upright (|roll| &lt; 1°) for good within 3 s.</summary>
        public static bool Stability(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            Rigidbody body = rig.Boat.Body;
            rig.MoveBoat(body.position, body.rotation * Quaternion.Euler(0f, 0f, 10f));
            float lastOver = 0f;
            float start = rig.Time;
            for (int i = 0; i < 72 * 8; i++)
            {
                rig.Step(Dt);
                if (Mathf.Abs(rig.Boat.Roll) >= 1f)
                {
                    lastOver = rig.Time - start;
                }
            }
            bool ok = AtMost(log, "stability.upright_after_10deg", lastOver, 3f, "s");
            ok &= AtMost(log, "stability.final_roll", Mathf.Abs(rig.Boat.Roll), 0.2f, "deg");
            return ok;
        }

        /// <summary>
        /// Collision: the boat runs bow first into a wall at the max speed (2.5 m/s); deceleration ≤ 3 m/s².
        /// <paramref name="wallDistance"/> = gap between bow and wall at the start, m.
        /// </summary>
        public static bool Collision(RowingScenarioRig rig, StringBuilder log, float wallDistance)
        {
            Settle(rig);
            Rigidbody body = rig.Boat.Body;
            Vector3 forward = body.rotation * Vector3.forward;
            var wall = new GameObject("ScenarioWall");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(wall, rig.Root.scene);
            wall.transform.position = body.position + forward * (BowAhead + wallDistance + 0.5f) + Vector3.up;
            wall.transform.rotation = body.rotation;
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(12f, 6f, 1f);
            Physics.SyncTransforms();
            // The whole rig runs at the max speed: a boat launched alone would first be braked by its own resting
            // oars (2 × 2 kg picked up through the oarlocks in one step), which is not a collision.
            body.linearVelocity = forward * MaxSpeed;
            rig.Left.Body.linearVelocity = forward * MaxSpeed;
            rig.Right.Body.linearVelocity = forward * MaxSpeed;
            rig.ResetStatistics();
            float peakStep = 0f;
            float previous = MaxSpeed;
            float bumperPeak = 0f;
            for (int i = 0; i < 72 * 8; i++)
            {
                rig.Step(Dt);
                bumperPeak = Mathf.Max(bumperPeak, rig.Bumper != null ? rig.Bumper.LastDeceleration : 0f);
                float v = rig.Boat.Speed;
                peakStep = Mathf.Max(peakStep, (previous - v) / Dt);
                previous = v;
            }
            bool ok = AtMost(log, "collision.deceleration_0.1s", rig.MaxDeceleration, 3f, "m/s2");
            ok &= AtMost(log, "collision.deceleration_single_step", peakStep, 3f, "m/s2");
            // The soft bumper did the stopping (not the contact solver): it must have braked, and within the limit.
            ok &= Check(log, "collision.bumper_deceleration", bumperPeak, 1f, 3f, "m/s2");
            ok &= AtMost(log, "collision.final_speed", rig.Boat.Speed, 0.1f, "m/s");
            ok &= AtMost(log, "collision.yaw", rig.MaxAbsYawRate, MaxYawRate, "deg/s");
            return ok;
        }

        /// <summary>
        /// Current only: the boat lies across the edge of a current lane (0.6 m/s core, 0.1 (m/s)/m ramp) and drifts
        /// with nobody paddling; yaw rate ≤ 10 °/s. <paramref name="lane"/> flows along +X and ramps along Z;
        /// <paramref name="rampCenterZ"/> = middle of the ramp.
        /// </summary>
        public static bool CurrentOnly(RowingScenarioRig rig, StringBuilder log, ICurrentField lane, float rampCenterZ)
        {
            Settle(rig);
            Rigidbody body = rig.Boat.Body;
            Vector3 p = body.position;
            p.z = rampCenterZ;
            rig.MoveBoat(p, body.rotation);
            rig.Water = new WaterQuery(null, new ConstantWaterLevel(rig.WaterLevel), lane);
            rig.ResetStatistics();
            rig.Run(25f, Dt);
            bool ok = AtMost(log, "current_only.yaw_rate", rig.MaxAbsYawRate, 10f, "deg/s");
            ok &= Check(log, "current_only.drift_speed", rig.MaxSpeed, 0.05f, 0.8f, "m/s");
            return ok;
        }

        // ------------------------------------------------------------------ easy rowing (the default style)

        /// <summary>
        /// One easy push cycle: both hands level at the height of the pins, <paramref name="travel"/> m toward the
        /// bow in <paramref name="driveTime"/> s and back in <paramref name="returnTime"/> s (smooth), the right hand
        /// travelling <paramref name="rightScale"/> of the left. Hands only move fore and aft, as a beginner pushes.
        /// </summary>
        public static void EasyCycle(RowingScenarioRig rig, float travel, float driveTime, float returnTime,
            float leftScale = 1f, float rightScale = 1f, bool reverse = false)
        {
            EasyHalf(rig, travel, driveTime, true, leftScale, rightScale, reverse);
            EasyHalf(rig, travel, returnTime, false, leftScale, rightScale, reverse);
        }

        private static void EasyHalf(RowingScenarioRig rig, float travel, float seconds, bool push, float leftScale, float rightScale, bool hold = false)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n;
                t = t * t * (3f - 2f * t);
                float along = (push ? t : 1f - t) - 0.5f;
                Rigidbody boat = rig.Boat.Body;
                rig.Oars.DriveHands(boat.position + boat.rotation * EasyHand(rig, Hand.Left, along * travel * leftScale),
                    boat.position + boat.rotation * EasyHand(rig, Hand.Right, along * travel * rightScale));
                rig.Oars.DriveHold(hold, hold);
                rig.Step(Dt);
            }
        }

        // Hand in the boat frame: beside the body at pin height, `z` m ahead of the middle of the push.
        private static Vector3 EasyHand(RowingScenarioRig rig, Hand hand, float z)
        {
            OarGeometry g = rig.Oars.Geometry(hand);
            return new Vector3(-g.Side * 0.30f, g.Pin.y, g.Pin.z + 0.05f + z);
        }

        private static void EasyStart(RowingScenarioRig rig, float travel)
        {
            Settle(rig);
            rig.Oars.Style = MyVrGame.Core.Settings.RowingStyle.Easy;
            EasyHalf(rig, travel, 0.6f, false, 1f, 1f); // hands to the start of a push, blades out
            rig.ResetStatistics();
            rig.Oars.ResetStatistics();
        }

        /// <summary>Easy, one relaxed double push from rest (0.4 m in 0.8 s): +0.6–0.7 m/s.</summary>
        public static bool EasyOnePush(RowingScenarioRig rig, StringBuilder log)
        {
            EasyStart(rig, 0.4f);
            EasyCycle(rig, 0.4f, 0.8f, 1.6f);
            bool ok = Check(log, "easy_one.speed_gain", rig.MaxForwardSpeed, 0.6f, 0.7f, "m/s");
            ok &= Comfort(log, "easy_one", rig, true);
            return ok;
        }

        /// <summary>
        /// Easy, relaxed pushes at 25 /min (0.4 m in 0.8 s, back in 1.6 s) for 60 s, the right hand 10 % shorter than
        /// the left: cruise ≥ 1.4 m/s after 8 pushes, speed ≤ 2.5 m/s, net yaw ≤ 3 °/s, comfort limits.
        /// </summary>
        public static bool EasyCruise(RowingScenarioRig rig, StringBuilder log)
        {
            EasyStart(rig, 0.4f);
            float minCycle = float.PositiveInfinity;
            float headingAt8 = 0f, timeAt8 = 0f;
            for (int stroke = 0; stroke < 25; stroke++)
            {
                float before = rig.SumForwardSpeed;
                int stepsBefore = rig.Steps;
                EasyCycle(rig, 0.4f, 0.8f, 1.6f, 1f, 0.9f);
                if (stroke == 7)
                {
                    headingAt8 = rig.HeadingChange;
                    timeAt8 = rig.Time;
                }
                if (stroke >= 8)
                {
                    minCycle = Mathf.Min(minCycle, (rig.SumForwardSpeed - before) / (rig.Steps - stepsBefore));
                }
            }
            bool ok = Check(log, "easy_cruise.min_cycle_speed_after_8", minCycle, 1.4f, 2.0f, "m/s");
            ok &= AtMost(log, "easy_cruise.max_speed", rig.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, "easy_cruise.net_yaw_rate_hands_10pct_unequal", Mathf.Abs(rig.HeadingChange - headingAt8) / (rig.Time - timeAt8), 3f, "deg/s");
            ok &= AtMost(log, "easy_cruise.pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            ok &= Comfort(log, "easy_cruise", rig, true);
            return ok;
        }

        /// <summary>Easy, hardest pushes (0.6 m in 0.4 s, back in 0.5 s) for 40 s: speed ≤ 2.5 m/s, comfort limits, roll ≤ 2°.</summary>
        public static bool EasyHard(RowingScenarioRig rig, StringBuilder log)
        {
            EasyStart(rig, 0.6f);
            for (int stroke = 0; stroke < 44; stroke++)
            {
                EasyCycle(rig, 0.6f, 0.4f, 0.5f);
            }
            bool ok = AtMost(log, "easy_hard.max_speed", rig.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, "easy_hard.pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            ok &= Comfort(log, "easy_hard", rig, true);
            return ok;
        }

        /// <summary>
        /// Easy, backing up: grip held the whole time, relaxed pulls at 25 /min (0.4 m toward the stern in 0.8 s,
        /// hands forward again in 1.6 s) for 12 pulls. Speed astern after 6 pulls 0.8–1.0 m/s, never over the
        /// reverse cap, and after the first second the boat never moves ahead (no forward jerk in the recovery).
        /// </summary>
        public static bool EasyReverse(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Oars.Style = MyVrGame.Core.Settings.RowingStyle.Easy;
            EasyHalf(rig, 0.4f, 0.6f, true, 1f, 1f); // hands forward, blades out (a push from rest is part of the set-up)
            for (int i = 0; i < 72 * 3; i++)
            {
                EasyHold(rig, 0.2f, false); // let the set-up push die away
            }
            float startSpeed = rig.Boat.ForwardSpeed;
            rig.ResetStatistics();
            rig.Oars.ResetStatistics();
            float maxForwardAfter1s = float.NegativeInfinity, maxAstern = 0f, minCycleAstern = float.PositiveInfinity;
            float start = rig.Time;
            for (int pull = 0; pull < 12; pull++)
            {
                float sum = 0f;
                int steps = 0;
                for (int half = 0; half < 2; half++)
                {
                    int n = Mathf.RoundToInt((half == 0 ? 0.8f : 1.6f) / Dt);
                    for (int i = 1; i <= n; i++)
                    {
                        float t = (float)i / n;
                        t = t * t * (3f - 2f * t);
                        float along = (half == 0 ? 1f - t : t) - 0.5f;
                        EasyHold(rig, along * 0.4f, true);
                        float v = rig.Boat.ForwardSpeed;
                        if (rig.Time - start > 1f)
                        {
                            maxForwardAfter1s = Mathf.Max(maxForwardAfter1s, v);
                        }
                        maxAstern = Mathf.Max(maxAstern, -v);
                        sum += -v;
                        steps++;
                    }
                }
                if (pull >= 6)
                {
                    minCycleAstern = Mathf.Min(minCycleAstern, sum / steps);
                }
            }
            log.Append("INFO easy_reverse.start_speed=").Append(startSpeed.ToString("F3", CultureInfo.InvariantCulture)).Append(" m/s\n");
            bool ok = Check(log, "easy_reverse.cycle_speed_astern_after_6", minCycleAstern, 0.8f, 1.0f, "m/s");
            ok &= AtMost(log, "easy_reverse.max_speed_astern", maxAstern, 1.05f, "m/s");
            ok &= AtMost(log, "easy_reverse.max_forward_speed_after_1s", maxForwardAfter1s, 0f, "m/s");
            // Speed lost per second: the first pull brakes what was left of the forward motion (brake cap 3 m/s²);
            // speed gained astern is in comfort_accel below.
            ok &= AtMost(log, "easy_reverse.deceleration", rig.MaxDeceleration, 3f, "m/s2");
            ok &= AtMost(log, "easy_reverse.pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            ok &= Comfort(log, "easy_reverse", rig, true);
            return ok;
        }

        // One step with both hands `z` m ahead of the middle of the stroke, grip held or not.
        private static void EasyHold(RowingScenarioRig rig, float z, bool hold)
        {
            Rigidbody boat = rig.Boat.Body;
            rig.Oars.DriveHands(boat.position + boat.rotation * EasyHand(rig, Hand.Left, z),
                boat.position + boat.rotation * EasyHand(rig, Hand.Right, z));
            rig.Oars.DriveHold(hold, hold);
            rig.Step(Dt);
        }

        /// <summary>
        /// Easy, brake: row up to 1.5 m/s, then hold the grip with the hands still. Below 0.1 m/s in &lt; 4 s, the
        /// deceleration within the 3 m/s² comfort cap, and the boat does not start backing up by itself.
        /// </summary>
        public static bool EasyBrake(RowingScenarioRig rig, StringBuilder log)
        {
            EasyStart(rig, 0.5f);
            for (int stroke = 0; stroke < 40 && rig.Boat.ForwardSpeed < 1.5f; stroke++)
            {
                EasyHalf(rig, 0.5f, 0.6f, true, 1f, 1f);
                if (rig.Boat.ForwardSpeed >= 1.5f)
                {
                    break;
                }
                EasyHalf(rig, 0.5f, 0.8f, false, 1f, 1f);
            }
            float from = rig.Boat.ForwardSpeed;
            rig.ResetStatistics();
            float stopped = -1f, minSpeed = float.PositiveInfinity;
            float t0 = rig.Time;
            for (int i = 0; i < 72 * 8; i++)
            {
                EasyHold(rig, 0.1f, true);
                float v = rig.Boat.ForwardSpeed;
                minSpeed = Mathf.Min(minSpeed, v);
                if (stopped < 0f && v < 0.1f)
                {
                    stopped = rig.Time - t0;
                }
            }
            log.Append("INFO easy_brake.from_speed=").Append(from.ToString("F3", CultureInfo.InvariantCulture)).Append(" m/s\n");
            bool ok = Check(log, "easy_brake.from_speed", from, 1.45f, 1.9f, "m/s");
            ok &= Check(log, "easy_brake.time_to_0.1", stopped, 0f, 4f, "s");
            ok &= AtMost(log, "easy_brake.deceleration", rig.MaxDeceleration, 3f, "m/s2");
            ok &= AtMost(log, "easy_brake.speed_astern_after_stop", -minSpeed, 0.05f, "m/s");
            return ok;
        }

        /// <summary>Easy, the right hand alone at 25 /min, 6 pushes: the boat turns to port 8–25° per push; yaw ≤ 30 °/s.</summary>
        public static bool EasyOneHand(RowingScenarioRig rig, StringBuilder log)
        {
            EasyStart(rig, 0.4f);
            for (int stroke = 0; stroke < 6; stroke++)
            {
                EasyCycle(rig, 0.4f, 0.8f, 1.6f, 0f, 1f);
            }
            bool ok = Check(log, "easy_one_hand.turn_per_push", -rig.HeadingChange / 6f, 8f, 25f, "deg");
            ok &= Comfort(log, "easy_one_hand", rig, true);
            return ok;
        }

        /// <summary>
        /// Replay recorded hands (<see cref="HandRecording"/>) into the oars in <paramref name="style"/>: prints mean
        /// and peak speed, heading change and the comfort numbers. Diagnostic for tuning on real hand motion.
        /// </summary>
        public static bool Replay(RowingScenarioRig rig, StringBuilder log, HandRecording recording, MyVrGame.Core.Settings.RowingStyle style, string name)
        {
            Settle(rig);
            rig.Oars.Style = style;
            int inWater = 0;
            for (int i = 0; i < recording.Count; i++)
            {
                HandSample s = recording[i];
                rig.Oars.DriveHandsRigLocal(s.LeftPosition, s.LeftTracked, s.LeftGrip > 0.5f || s.LeftTrigger > 0.5f,
                    s.RightPosition, s.RightTracked, s.RightGrip > 0.5f || s.RightTrigger > 0.5f);
                rig.Step(recording.Step);
                inWater += rig.Left.InWater || rig.Right.InWater ? 1 : 0;
            }
            CultureInfo c = CultureInfo.InvariantCulture;
            log.Append("INFO replay.").Append(name).Append(' ').Append(style).Append(" seconds=").Append(recording.Duration.ToString("F1", c))
                .Append(" mean_speed=").Append((rig.SumForwardSpeed / Mathf.Max(1, rig.Steps)).ToString("F3", c))
                .Append(" max_speed=").Append(rig.MaxForwardSpeed.ToString("F3", c))
                .Append(" m/s heading_change=").Append(rig.HeadingChange.ToString("F1", c))
                .Append(" deg blade_in_water=").Append((100f * inWater / Mathf.Max(1, recording.Count)).ToString("F0", c)).Append(" %\n");
            bool ok = AtMost(log, "replay." + name + ".max_speed", rig.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, "replay." + name + ".pin_drift", rig.Oars.MaxPinDrift * 1000f, MaxPinDrift * 1000f, "mm");
            ok &= Comfort(log, "replay." + name, rig, true);
            return ok;
        }

        /// <summary>Timestep robustness: 20 s of normal strokes at 1/72 s and 1/144 s agree within 10 %, no blow-up.</summary>
        public static bool Timestep(RowingScenarioRig coarse, RowingScenarioRig fine, StringBuilder log)
        {
            Both(coarse, log, RowingStrokeKind.Normal, 20f, 1f / 72f, false, out float a);
            Both(fine, log, RowingStrokeKind.Normal, 20f, 1f / 144f, false, out float b);
            float difference = Mathf.Abs(a - b) / Mathf.Max(1e-3f, b) * 100f;
            bool ok = AtMost(log, "timestep.speed_difference_72_vs_144", difference, 10f, "%");
            ok &= AtMost(log, "timestep.max_speed_72", coarse.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, "timestep.max_speed_144", fine.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, "timestep.max_roll_144", fine.MaxAbsRoll, MaxRoll, "deg");
            log.Append("INFO timestep.speed_72=").Append(a.ToString("F3", CultureInfo.InvariantCulture))
                .Append(" speed_144=").Append(b.ToString("F3", CultureInfo.InvariantCulture)).Append(" m/s\n");
            return ok;
        }

        /// <summary>
        /// Cost: mean time of one fixed step (forces + simulation) while rowing, ≤ 1.0 ms (09-performance.md; Editor
        /// = first estimate), and 0 B of managed allocation over 600 steps.
        /// </summary>
        public static bool Cost(RowingScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(RowingStroke.Normal());
            rig.Run(3f, Dt); // warm up (JIT, first contacts)
            const int steps = 600;
            var watch = new Stopwatch();
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            watch.Start();
            for (int i = 0; i < steps; i++)
            {
                rig.Step(Dt);
            }
            watch.Stop();
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
            float ms = (float)(watch.Elapsed.TotalMilliseconds / steps);
            bool ok = AtMost(log, "cost.physics_ms_per_step", ms, 1.0f, "ms");
            ok &= AtMost(log, "cost.gc_bytes_600_steps", allocated, 0f, "B");
            return ok;
        }
    }
}
