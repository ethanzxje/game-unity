using System.Diagnostics;
using System.Globalization;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// The scripted paddling scenarios of 02-gameplay.md "Paddling" (scenario table) and the comfort limits of
    /// 07-comfort.md, each run on a fresh <see cref="PaddleScenarioRig"/>. Every check appends one line
    /// <c>SCENARIO &lt;name&gt; value=… band=… PASS|FAIL</c> and returns whether all its rows passed. Used by the
    /// PlayMode acceptance tests and by the editor tuning run, so both read the same numbers.
    /// </summary>
    public static class PaddleScenarios
    {
        /// <summary>Fixed step of the game (08-architecture.md).</summary>
        public const float Dt = 1f / 72f;

        // Bands: 02-gameplay.md "Numbers" + scenario table; 07-comfort.md "Limits".
        public const float MaxSpeed = 2.5f;
        public const float MaxAcceleration = 1.5f;
        public const float MaxYawRate = 30f;
        public const float MaxRoll = 2f;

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

        private static bool Comfort(StringBuilder log, string prefix, PaddleScenarioRig rig, bool roll)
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

        /// <summary>Let the boat settle on the water with nobody paddling.</summary>
        public static void Settle(PaddleScenarioRig rig, float seconds = 3f, float dt = Dt)
        {
            rig.Run(seconds, dt);
            rig.ResetStatistics();
            rig.Grip.ResetStatistics();
        }

        /// <summary>Draft at rest 0.10–0.14 m; no drift or spin at rest.</summary>
        public static bool RestDraft(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig, 4f);
            rig.Run(2f, Dt);
            bool ok = Check(log, "rest.draft", rig.Boat.LastHull.Draft, 0.10f, 0.14f, "m");
            ok &= AtMost(log, "rest.drift_speed", rig.MaxSpeed, 0.005f, "m/s");
            ok &= AtMost(log, "rest.spin", rig.MaxAbsYawRate, 0.05f, "deg/s");
            return ok;
        }

        /// <summary>
        /// At rest on the real waves (no strokes) for <paramref name="seconds"/>: the hull follows the orbital motion,
        /// so speed and yaw rate oscillate; the scenario prints the peaks and the net drift (position and heading
        /// change after the first 10 s / time). Diagnostic: INFO lines; the docs have no at-rest-on-waves band yet, so only
        /// the comfort caps are checked.
        /// </summary>
        public static bool RestOnWaves(PaddleScenarioRig rig, StringBuilder log, WaterQuery water, float seconds)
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
            // Only limits the docs already have (07-comfort.md): speed and yaw caps, no limiter clamp.
            bool ok = AtMost(log, "rest_waves.comfort_speed", rig.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, "rest_waves.comfort_yaw", rig.MaxAbsYawRate, MaxYawRate, "deg/s");
            ok &= AtMost(log, "rest_waves.limiter_clamps", rig.Boat.LimitClampCount, 0f, "steps");
            return ok;
        }

        /// <summary>1 normal stroke from rest: +0.5–0.7 m/s.</summary>
        public static bool OneStroke(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(StrokeParams.Normal(BoatSide.Right, false));
            while (rig.Script.StrokeIndex < 1 && rig.Steps < 400)
            {
                rig.Step(Dt);
            }
            bool ok = Check(log, "one_stroke.speed_gain", rig.MaxForwardSpeed, 0.5f, 0.7f, "m/s");
            ok &= Comfort(log, "one_stroke", rig, true);
            return ok;
        }

        /// <summary>
        /// Alternating strokes for <paramref name="seconds"/>. Normal: every stroke cycle from the 9th on averages
        /// 1.2–1.8 m/s and the net yaw rate is ≤ 3 °/s. Hard: speed never above 2.5 m/s, 0 involuntary releases.
        /// Returns the mean speed of the last 6 s in <paramref name="finalSpeed"/>.
        /// </summary>
        public static bool Alternating(PaddleScenarioRig rig, StringBuilder log, StrokeKind kind, float seconds,
            float dt, bool check, out float finalSpeed)
        {
            Settle(rig, 3f, dt);
            StrokeParams pattern = kind == StrokeKind.Hard ? StrokeParams.Hard(BoatSide.Right, true) : StrokeParams.Normal(BoatSide.Right, true);
            rig.Begin(pattern);
            string name = kind == StrokeKind.Hard ? "hard_alternating" : "normal_alternating";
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
            if (kind == StrokeKind.Normal)
            {
                ok &= Check(log, name + ".cruise_min_after_8_strokes", minCycle, 1.2f, 1.8f, "m/s");
                ok &= Check(log, name + ".cruise_max_after_8_strokes", maxCycle, 1.2f, 1.8f, "m/s");
                float net = Mathf.Abs(rig.HeadingChange - headingAt8) / Mathf.Max(1e-3f, rig.Time - timeAt8);
                ok &= AtMost(log, name + ".net_yaw_rate", net, 3f, "deg/s");
                log.Append("INFO ").Append(name).Append(".mean_abs_yaw_rate=")
                    .Append((rig.SumAbsYawRate / rig.Steps).ToString("F2", CultureInfo.InvariantCulture)).Append(" deg/s\n");
            }
            ok &= AtMost(log, name + ".max_speed", rig.MaxSpeed, MaxSpeed, "m/s");
            ok &= AtMost(log, name + ".involuntary_releases", rig.Grip.InvoluntaryReleases, 0f, "count");
            log.Append("INFO ").Append(name).Append(".max_hand_separation=")
                .Append((rig.Grip.MaxSeparation * 1000f).ToString("F1", CultureInfo.InvariantCulture)).Append(" mm final_speed=")
                .Append(finalSpeed.ToString("F3", CultureInfo.InvariantCulture)).Append(" m/s\n");
            ok &= Comfort(log, name, rig, true);
            return ok;
        }

        /// <summary>Normal strokes on one side, 10 strokes: 15–25° of turn per stroke.</summary>
        public static bool OneSide(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(StrokeParams.Normal(BoatSide.Right, false));
            while (rig.Script.StrokeIndex < 10 && rig.Steps < 2000)
            {
                rig.Step(Dt);
            }
            bool ok = Check(log, "one_side.turn_per_stroke", Mathf.Abs(rig.HeadingChange) / 10f, 15f, 25f, "deg");
            ok &= Comfort(log, "one_side", rig, true);
            return ok;
        }

        /// <summary>Sweep strokes on one side: pivot at 20–30 °/s (mean yaw rate while the blade pulls, strokes 3–8).</summary>
        public static bool Sweep(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(StrokeParams.Sweep(BoatSide.Right));
            float sum = 0f;
            int n = 0;
            while (rig.Script.StrokeIndex < 8 && rig.Steps < 2000)
            {
                rig.Step(Dt);
                if (rig.Script.StrokeIndex >= 2 && rig.Script.CurrentPhase == StrokeScript.Phase.Pull)
                {
                    sum += Mathf.Abs(rig.Boat.YawRate);
                    n++;
                }
            }
            bool ok = Check(log, "sweep.yaw_rate", n > 0 ? sum / n : 0f, 20f, 30f, "deg/s");
            log.Append("INFO sweep.mean_yaw_rate_whole_cycle=")
                .Append((Mathf.Abs(rig.HeadingChange) / rig.Time).ToString("F2", CultureInfo.InvariantCulture)).Append(" deg/s\n");
            ok &= Comfort(log, "sweep", rig, true);
            return ok;
        }

        /// <summary>Stop at 1.5 m/s: 0.75 m/s after 2.5–4 s, 0.1 m/s after 8–12 s.</summary>
        public static bool CoastDown(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(StrokeParams.Hard(BoatSide.Right, true));
            while (rig.Boat.ForwardSpeed < 1.56f && rig.Steps < 72 * 40)
            {
                rig.Step(Dt);
            }
            rig.StopPaddling();
            float t0 = -1f, half = -1f, slow = -1f;
            float previous = rig.Boat.ForwardSpeed;
            bool monotonic = true;
            for (int i = 0; i < 72 * 25 && slow < 0f; i++)
            {
                rig.Step(Dt);
                float v = rig.Boat.ForwardSpeed;
                if (t0 < 0f)
                {
                    if (v <= 1.5f && rig.Script.CurrentPhase != StrokeScript.Phase.Pull && rig.Script.CurrentPhase != StrokeScript.Phase.Lift)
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

        /// <summary>Closed system: normal strokes with the blade held in the air change the boat speed by &lt; 0.02 m/s.</summary>
        public static bool ClosedSystem(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            StrokeParams air = StrokeParams.Normal(BoatSide.Right, true);
            air.Depth = -0.45f;
            rig.Begin(air);
            while (rig.Script.StrokeIndex < 6 && rig.Steps < 1500)
            {
                rig.Step(Dt);
            }
            return AtMost(log, "closed_system.speed_change", rig.MaxSpeed, 0.02f, "m/s");
        }

        /// <summary>Stability: released from 10° of roll, the boat is upright (|roll| &lt; 1°) for good within 3 s.</summary>
        public static bool Stability(PaddleScenarioRig rig, StringBuilder log)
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
        public static bool Collision(PaddleScenarioRig rig, StringBuilder log, float wallDistance)
        {
            Settle(rig);
            Rigidbody body = rig.Boat.Body;
            Vector3 forward = body.rotation * Vector3.forward;
            var wall = new GameObject("ScenarioWall");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(wall, rig.Root.scene);
            wall.transform.position = body.position + forward * (1.5f + wallDistance + 0.5f) + Vector3.up;
            wall.transform.rotation = body.rotation;
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(12f, 6f, 1f);
            Physics.SyncTransforms();
            body.linearVelocity = forward * MaxSpeed;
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
        public static bool CurrentOnly(PaddleScenarioRig rig, StringBuilder log, ICurrentField lane, float rampCenterZ)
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

        /// <summary>Timestep robustness: 20 s of normal alternating strokes at 1/72 s and 1/144 s agree within 10 %, no blow-up.</summary>
        public static bool Timestep(PaddleScenarioRig coarse, PaddleScenarioRig fine, StringBuilder log)
        {
            Alternating(coarse, log, StrokeKind.Normal, 20f, 1f / 72f, false, out float a);
            Alternating(fine, log, StrokeKind.Normal, 20f, 1f / 144f, false, out float b);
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
        /// Cost: mean time of one fixed step (forces + simulation) while paddling, ≤ 1.0 ms (09-performance.md; Editor
        /// = first estimate), and 0 B of managed allocation over 600 steps.
        /// </summary>
        public static bool Cost(PaddleScenarioRig rig, StringBuilder log)
        {
            Settle(rig);
            rig.Begin(StrokeParams.Normal(BoatSide.Right, true));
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
