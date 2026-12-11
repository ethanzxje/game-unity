using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Scripted rower (02-gameplay.md "Rowing", test seam): turns a <see cref="RowingStroke"/> into the two handle
    /// points, in the boat frame, that <c>OarRig.DriveHands</c> takes. Plain C#, deterministic, no allocation per step.
    /// Each oar cycles drive (blade drops in at the catch, then sweeps at the stroke's blade speed THROUGH THE WATER)
    /// → lift (blade leaves while it still moves with the water) → recover (carried back in the air). The water that
    /// streams past a moving boat is added to the sweep, as a rower's hands do: the blade is planted and the boat is
    /// levered past it. A drive ends when its time is up or the handle travel is used.
    /// </summary>
    public sealed class RowingScript
    {
        public enum Phase
        {
            Idle = 0,
            Drive = 1,
            Lift = 2,
            Recover = 3,
        }

        private readonly OarGeometry[] geometry = new OarGeometry[2];
        private readonly RowerGeometry rower;
        private readonly Phase[] phase = new Phase[2];
        private readonly RowingStroke.OarAction[] action = new RowingStroke.OarAction[2];
        private readonly float[] sweep = new float[2];
        private readonly float[] lift = new float[2];
        private readonly float[] slip = new float[2];
        private readonly float[] exitSlip = new float[2];
        private readonly float[] phaseTime = new float[2];
        private readonly float[] recoverFrom = new float[2];
        private readonly float[] recoverStart = new float[2];
        private readonly float[] liftFrom = new float[2];
        private RowingStroke stroke;
        private float cycleTime;
        private float cycleCarry;
        private float half;
        private bool stopRequested;
        private bool running;

        public RowingScript(OarGeometry left, OarGeometry right, RowerGeometry rower)
        {
            geometry[0] = left;
            geometry[1] = right;
            this.rower = rower;
            for (int i = 0; i < 2; i++)
            {
                lift[i] = AirLift(i);
            }
        }

        /// <summary>Strokes finished since <see cref="Begin"/>.</summary>
        public int StrokeIndex { get; private set; }

        /// <summary>True from <see cref="Begin"/> until a requested stop has finished its stroke.</summary>
        public bool Running => running;

        /// <summary>True while any blade is in its drive or lift (in or leaving the water).</summary>
        public bool AnyBladeWorking => IsWorking(0) || IsWorking(1);

        /// <summary>True while any blade is in its drive.</summary>
        public bool AnyBladeDriving => phase[0] == Phase.Drive || phase[1] == Phase.Drive;

        public Phase CurrentPhase(Hand hand) => phase[(int)hand];

        /// <summary>Sweep and lift the script holds the oar of <paramref name="hand"/> at, rad (<see cref="OarGeometry"/>).</summary>
        public float Sweep(Hand hand) => sweep[(int)hand];
        public float Lift(Hand hand) => lift[(int)hand];

        /// <summary>Speed of the blade through the water the script asks for now, m/s.</summary>
        public float Slip(Hand hand) => slip[(int)hand];

        /// <summary>Where the hand holds the handle, boat frame.</summary>
        public Vector3 HandPoint(Hand hand)
        {
            int i = (int)hand;
            return OarMath.HandlePoint(geometry[i], sweep[i], lift[i]);
        }

        /// <summary>Blade centre, boat frame (where the rig measures the water streaming past).</summary>
        public Vector3 BladePoint(Hand hand)
        {
            int i = (int)hand;
            return OarMath.OutboardPoint(geometry[i], geometry[i].BladeCenter, sweep[i], lift[i]);
        }

        /// <summary>Start rowing <paramref name="pattern"/>: the oars go to the catch and the first drive begins.</summary>
        public void Begin(in RowingStroke pattern)
        {
            stroke = pattern;
            half = Mathf.Asin(Mathf.Clamp(stroke.HandleTravel / (2f * geometry[0].Inboard), 0f, 1f));
            action[0] = stroke.Left;
            action[1] = stroke.Right;
            StrokeIndex = 0;
            stopRequested = false;
            running = true;
            cycleCarry = 0f;
            StartCycle();
        }

        /// <summary>Finish: blades out now, carried to the catch position and held there in the air.</summary>
        public void Stop()
        {
            stopRequested = true;
            for (int i = 0; i < 2; i++)
            {
                if (phase[i] == Phase.Drive)
                {
                    BeginLift(i);
                }
            }
        }

        /// <summary>
        /// Advance by <paramref name="dt"/>. <paramref name="leftThrough"/> / <paramref name="rightThrough"/>: velocity
        /// of the boat at each blade point relative to the water, boat frame, m/s.
        /// </summary>
        public void Advance(float dt, Vector3 leftThrough, Vector3 rightThrough)
        {
            if (!running)
            {
                return;
            }
            cycleTime += dt;
            AdvanceOar(0, dt, leftThrough);
            AdvanceOar(1, dt, rightThrough);
            // The period ends on the step nearest to it: a sum of float steps lands just under the period
            // (144 × 1/72 s = 1.9999965 s), which would cost one extra step per stroke (29.8 /min instead of 30).
            if (cycleTime >= stroke.Period - 0.5f * dt && !IsWorking(0) && !IsWorking(1))
            {
                // Carry the rounding remainder into the next cycle so the rate does not drift; a cycle that ran long
                // because a blade was still in the water starts the next one from zero.
                float remainder = cycleTime - stroke.Period;
                cycleCarry = Mathf.Abs(remainder) < dt ? remainder : 0f;
                StrokeIndex++;
                if (stopRequested)
                {
                    running = false;
                    phase[0] = Phase.Idle;
                    phase[1] = Phase.Idle;
                }
                else
                {
                    StartCycle();
                }
            }
        }

        private bool IsWorking(int i)
        {
            return phase[i] == Phase.Drive || phase[i] == Phase.Lift;
        }

        private float Direction(int i)
        {
            return action[i] == RowingStroke.OarAction.Push ? 1f : action[i] == RowingStroke.OarAction.Pull ? -1f : 0f;
        }

        private float AirLift(int i)
        {
            return OarMath.LiftForTipClearance(geometry[i], rower.PinHeight, rower.TipClearance);
        }

        private float DepthLift(int i)
        {
            return OarMath.LiftForBladeDepth(geometry[i], rower.PinHeight, stroke.Depth);
        }

        private void StartCycle()
        {
            cycleTime = cycleCarry;
            cycleCarry = 0f;
            for (int i = 0; i < 2; i++)
            {
                float direction = Direction(i);
                phaseTime[i] = 0f;
                slip[i] = 0f;
                if (direction == 0f)
                {
                    phase[i] = Phase.Recover;
                    recoverFrom[i] = sweep[i];
                    recoverStart[i] = 0f;
                    lift[i] = AirLift(i);
                }
                else
                {
                    phase[i] = Phase.Drive;
                    sweep[i] = -direction * half;
                    lift[i] = AirLift(i);
                }
            }
        }

        private void BeginLift(int i)
        {
            phase[i] = Phase.Lift;
            phaseTime[i] = 0f;
            exitSlip[i] = slip[i];
            liftFrom[i] = lift[i];
        }

        private void AdvanceOar(int i, float dt, Vector3 through)
        {
            float direction = Direction(i);
            OarGeometry g = geometry[i];
            if (phase[i] == Phase.Drive || phase[i] == Phase.Lift)
            {
                phaseTime[i] += dt;
                // The blade moves along this (boat frame); the water streams past the boat along it at `carried`.
                Vector3 along = OarMath.BladePushDirection(g.Side, sweep[i]) * direction;
                float carried = Mathf.Max(0f, -Vector3.Dot(through, along));
                float liftDuration = stroke.DriveTime * rower.LiftShare;
                float radius = Mathf.Max(0.1f, g.BladeCenter * Mathf.Cos(lift[i]));
                if (phase[i] == Phase.Drive)
                {
                    slip[i] = stroke.BladeSpeed * Trapezoid(phaseTime[i] / stroke.DriveTime, rower.RampShare);
                    lift[i] = Mathf.Lerp(AirLift(i), DepthLift(i), Smooth(phaseTime[i] / (stroke.DriveTime * rower.PlungeShare)));
                    sweep[i] += direction * (carried + slip[i]) / radius * dt;
                    // Release early enough that the blade is out when the handle travel ends.
                    float remaining = half - direction * sweep[i];
                    float needed = (carried + 0.5f * slip[i]) / radius * liftDuration;
                    if (phaseTime[i] >= stroke.DriveTime - liftDuration || remaining <= needed)
                    {
                        BeginLift(i);
                    }
                }
                else
                {
                    float t = Mathf.Clamp01(phaseTime[i] / liftDuration);
                    slip[i] = exitSlip[i] * (1f - t);
                    lift[i] = Mathf.Lerp(liftFrom[i], AirLift(i), Smooth(t));
                    sweep[i] += direction * (carried + slip[i]) / radius * dt;
                    if (t >= 1f)
                    {
                        phase[i] = Phase.Recover;
                        recoverFrom[i] = sweep[i];
                        recoverStart[i] = cycleTime;
                        slip[i] = 0f;
                    }
                }
                sweep[i] = Mathf.Clamp(sweep[i], g.SweepMin, g.SweepMax);
            }
            else if (phase[i] == Phase.Recover)
            {
                // Back to the next catch (or to athwartships for an oar that is held out) by the end of the period.
                float to = -direction * half;
                float span = Mathf.Max(1e-3f, stroke.Period - recoverStart[i]);
                sweep[i] = Mathf.Lerp(recoverFrom[i], to, Smooth((cycleTime - recoverStart[i]) / span));
                lift[i] = AirLift(i);
            }
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>0 → 1 over <paramref name="ramp"/>, 1 in the middle, back to 0 at x = 1; 0 outside 0..1.</summary>
        public static float Trapezoid(float x, float ramp)
        {
            if (x <= 0f || x >= 1f)
            {
                return 0f;
            }
            if (ramp <= 0f)
            {
                return 1f;
            }
            return Mathf.Min(1f, Mathf.Min(x / ramp, (1f - x) / ramp));
        }
    }
}
