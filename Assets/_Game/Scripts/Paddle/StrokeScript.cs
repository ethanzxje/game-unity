using MyVrGame.Boat;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Synthetic paddler (08-architecture.md test seam): turns a stroke pattern (side, rate, depth, power) into the
    /// two hand poses that <c>PaddleGrip.DriveHands</c> takes, so scenarios paddle without a headset. Plain C#; all
    /// poses are in the level boat frame (origin = waterline, midship; +Z bow, +X starboard).
    /// A cycle: catch (blade lowered in) → pull (blade speed through the water on a trapezoid up to the power) →
    /// exit (lifted out at the duration or at the end of reach) → recovery in the air round the bow side to the next
    /// catch. The left hand holds the top grip, the right hand the shaft, on both sides (only the two grip points
    /// matter to the physics).
    /// </summary>
    public sealed class StrokeScript
    {
        /// <summary>Part of the stroke cycle.</summary>
        public enum Phase
        {
            Idle = 0,
            Pull = 1,
            Lift = 2,
            Recover = 3,
        }

        private readonly StrokeGeometry g;
        private StrokeParams p;
        private float period;
        private float cycleTime;
        private float inWaterTime;
        private float liftTime;
        private float travel;
        private float exitSlip;
        private float recoverStart;
        private bool stopRequested;
        private BoatSide side;
        private BoatSide recoverSide;

        // Recovery start state.
        private Vector3 fromBlade;
        private Vector3 fromAim;
        private Vector3 fromFace;

        public StrokeScript(StrokeGeometry geometry)
        {
            g = geometry;
            CurrentPhase = Phase.Idle;
            PaddleRotation = Quaternion.identity;
        }

        public Phase CurrentPhase { get; private set; }

        /// <summary>Strokes finished (cycles completed) since <see cref="Begin"/>.</summary>
        public int StrokeIndex { get; private set; }

        /// <summary>Side of the current stroke.</summary>
        public BoatSide Side => side;

        /// <summary>Blade centre, boat frame.</summary>
        public Vector3 BladeCenter { get; private set; }

        /// <summary>Paddle rotation, boat frame (+Y shaft to the top grip, +Z blade normal).</summary>
        public Quaternion PaddleRotation { get; private set; }

        /// <summary>Top-grip hand pose, boat frame.</summary>
        public Pose LeftHand { get; private set; }

        /// <summary>Shaft hand pose, boat frame.</summary>
        public Pose RightHand { get; private set; }

        /// <summary>Direction the blade is pulled in (unit, boat frame); zero outside the pull.</summary>
        public Vector3 PullDirection { get; private set; }

        /// <summary>Blade speed through the water the script asks for right now, m/s.</summary>
        public float Slip { get; private set; }

        /// <summary>Start paddling with <paramref name="pattern"/>; the blade starts in the air at the catch.</summary>
        public void Begin(StrokeParams pattern)
        {
            p = pattern;
            period = 60f / Mathf.Max(1f, p.RatePerMinute);
            side = p.Side;
            StrokeIndex = 0;
            stopRequested = false;
            StartPull();
            Evaluate();
        }

        /// <summary>Stop paddling: the blade is lifted out now and carried to the catch position, where it stays.</summary>
        public void Stop()
        {
            stopRequested = true;
            if (CurrentPhase == Phase.Pull)
            {
                BeginLift();
            }
        }

        /// <summary>
        /// Advance by <paramref name="dt"/>. <paramref name="boatPointVelocity"/> = velocity through the water of
        /// the boat-fixed point under the blade, in the boat frame (m/s): with a water-referenced pattern the blade
        /// is moved that much faster in the boat, so its speed through the water stays on the profile.
        /// </summary>
        public void Advance(float dt, Vector3 boatPointVelocity)
        {
            if (CurrentPhase == Phase.Idle)
            {
                Evaluate();
                return;
            }
            cycleTime += dt;
            float carried = 0f;
            if (p.WaterReferenced && (CurrentPhase == Phase.Pull || CurrentPhase == Phase.Lift))
            {
                // Water streams past the boat along the pull direction at this speed.
                carried = Mathf.Max(0f, -Vector3.Dot(boatPointVelocity, PullDirection));
            }
            if (CurrentPhase == Phase.Pull)
            {
                inWaterTime += dt;
                Slip = p.Power * Trapezoid(inWaterTime / p.Duration, g.RampShare);
                travel += (carried + Slip) * dt;
                if (inWaterTime >= p.Duration * (1f - g.LiftShare) || travel >= Reach())
                {
                    BeginLift();
                }
            }
            else if (CurrentPhase == Phase.Lift)
            {
                liftTime += dt;
                float liftDuration = p.Duration * g.LiftShare;
                Slip = exitSlip * Mathf.Clamp01(1f - liftTime / liftDuration);
                travel += (carried + Slip) * dt;
                if (liftTime >= liftDuration)
                {
                    Evaluate();
                    CurrentPhase = Phase.Recover;
                    recoverStart = cycleTime;
                    fromBlade = BladeCenter;
                    fromAim = AimPoint(travel);
                    fromFace = -PullDirection;
                    recoverSide = p.Alternate && !stopRequested ? Other(side) : side;
                    Slip = 0f;
                }
            }
            else if (CurrentPhase == Phase.Recover && cycleTime >= period)
            {
                StrokeIndex++;
                side = recoverSide;
                if (stopRequested)
                {
                    CurrentPhase = Phase.Idle;
                    travel = 0f;
                    inWaterTime = 0f;
                }
                else
                {
                    StartPull();
                }
            }
            Evaluate();
        }

        private void StartPull()
        {
            CurrentPhase = Phase.Pull;
            cycleTime = 0f;
            inWaterTime = 0f;
            liftTime = 0f;
            travel = 0f;
            Slip = 0f;
        }

        private void BeginLift()
        {
            CurrentPhase = Phase.Lift;
            liftTime = 0f;
            exitSlip = Slip;
        }

        private float Reach()
        {
            return p.Kind == StrokeKind.Sweep
                ? (g.SweepEndDegrees - g.SweepStartDegrees) * Mathf.Deg2Rad * g.SweepRadius
                : g.MaxTravel;
        }

        private float SideSign(BoatSide s)
        {
            return s == BoatSide.Right ? 1f : -1f;
        }

        // Blade centre on the water line of the path after `s` metres of travel (y = 0), and the pull direction.
        private Vector3 PathPoint(BoatSide s, float distance, out Vector3 direction)
        {
            float sign = SideSign(s);
            if (p.Kind == StrokeKind.Sweep)
            {
                float angle = g.SweepStartDegrees * Mathf.Deg2Rad + distance / g.SweepRadius;
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                direction = new Vector3(sign * cos, 0f, -sin);
                return new Vector3(sign * g.SweepRadius * sin, 0f, g.SeatZ + 0.1f + g.SweepRadius * cos);
            }
            direction = Vector3.back;
            return new Vector3(sign * g.Lateral, 0f, g.SeatZ + g.CatchAhead - distance);
        }

        // Point the top of the shaft leans to.
        private Vector3 AimPoint(BoatSide s, float distance)
        {
            float sign = SideSign(s);
            if (p.Kind == StrokeKind.Sweep)
            {
                return new Vector3(sign * 0.1f, g.SweepTopHandHeight, g.SeatZ + 0.1f);
            }
            float bladeZ = g.SeatZ + g.CatchAhead - distance;
            float midZ = g.SeatZ + 0.1f;
            return new Vector3(sign * g.TopHandLateral, g.TopHandHeight, midZ + g.TopHandLead + g.TopHandFollow * (bladeZ - midZ));
        }

        private Vector3 AimPoint(float distance)
        {
            return AimPoint(side, distance);
        }

        private void Evaluate()
        {
            Vector3 blade, aim, face;
            float airY = g.AirHeight;
            if (CurrentPhase == Phase.Pull || CurrentPhase == Phase.Lift)
            {
                blade = PathPoint(side, travel, out Vector3 direction);
                PullDirection = direction;
                float down = CurrentPhase == Phase.Pull
                    ? Smooth(inWaterTime / (p.Duration * g.PlungeShare))
                    : 1f - Smooth(liftTime / (p.Duration * g.LiftShare));
                blade.y = Mathf.Lerp(airY, -p.Depth, down);
                aim = AimPoint(travel);
                face = -direction;
            }
            else
            {
                BoatSide next = CurrentPhase == Phase.Recover ? recoverSide : side;
                Vector3 toBlade = PathPoint(next, 0f, out Vector3 nextDirection);
                toBlade.y = airY;
                Vector3 toAim = AimPoint(next, 0f);
                float t = CurrentPhase == Phase.Idle ? 1f : Smooth((cycleTime - recoverStart) / Mathf.Max(1e-3f, period - recoverStart));
                if (CurrentPhase == Phase.Idle)
                {
                    blade = toBlade;
                }
                else
                {
                    // Round the seat on the bow side: interpolate the blade's bearing and radius, not a straight line.
                    Vector2 a = new Vector2(fromBlade.x, fromBlade.z - g.SeatZ);
                    Vector2 b = new Vector2(toBlade.x, toBlade.z - g.SeatZ);
                    float bearing = Mathf.Lerp(Mathf.Atan2(a.x, a.y), Mathf.Atan2(b.x, b.y), t);
                    float radius = Mathf.Lerp(a.magnitude, b.magnitude, t);
                    blade = new Vector3(radius * Mathf.Sin(bearing), 0f, g.SeatZ + radius * Mathf.Cos(bearing));
                    blade.y = Mathf.Lerp(fromBlade.y, airY, t) + 0.12f * Mathf.Sin(Mathf.PI * t);
                }
                aim = Vector3.Lerp(fromAim, toAim, t);
                face = Vector3.Lerp(fromFace, -nextDirection, t);
                PullDirection = Vector3.zero;
            }

            Vector3 up = aim - blade;
            float length = up.magnitude;
            up = length > 1e-4f ? up / length : Vector3.up;
            Vector3 normal = face - up * Vector3.Dot(face, up);
            if (normal.sqrMagnitude < 1e-6f)
            {
                normal = Vector3.Cross(up, Vector3.right);
            }
            normal.Normalize();
            Quaternion rotation = Quaternion.LookRotation(normal, up);
            BladeCenter = blade;
            PaddleRotation = rotation;
            LeftHand = new Pose(blade + up * (g.TopGripY - g.BladeCenterY), rotation);
            RightHand = new Pose(blade + up * (g.LowerGripY - g.BladeCenterY), rotation);
        }

        private static BoatSide Other(BoatSide s)
        {
            return s == BoatSide.Right ? BoatSide.Left : BoatSide.Right;
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>Trapezoid 0 → 1 → 0 over x in [0, 1] with ramps of width <paramref name="ramp"/>.</summary>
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
