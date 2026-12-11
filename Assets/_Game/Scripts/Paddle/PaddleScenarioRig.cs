using MyVrGame.Boat;
using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Scripted-scenario harness (02-gameplay.md "Test seam"): owns the fixed step of one boat + paddle in its own
    /// physics scene. Each <see cref="Step"/>: the <see cref="StrokeScript"/> makes the hand poses →
    /// <c>PaddleGrip.DriveHands</c> → grip, blade, hull and bumper apply their forces → the physics scene simulates
    /// one step. Deterministic and faster than real time; no allocation per step. Keeps the running statistics the
    /// acceptance table needs.
    /// </summary>
    public sealed class PaddleScenarioRig
    {
        private const int WindowCapacity = 64;

        private readonly FloatingProp[] props;
        private readonly PhysicsScene scene;
        private readonly float[] speedWindow = new float[WindowCapacity];
        private int windowCount;
        private int windowHead;
        private bool driving;
        private bool snapped;
        private double time;

        public PaddleScenarioRig(GameObject root, BoatBody boat, BoatBumper bumper, PaddleBody paddle, PaddleGrip grip,
            FloatingProp[] props, PhysicsScene scene, StrokeGeometry geometry, float waterLevel)
        {
            Root = root;
            Boat = boat;
            Bumper = bumper;
            Paddle = paddle;
            Grip = grip;
            this.props = props ?? new FloatingProp[0];
            this.scene = scene;
            WaterLevel = waterLevel;
            Script = new StrokeScript(geometry);
            boat.ManualStepping = true;
            paddle.ManualStepping = true;
            grip.ManualStepping = true;
            boat.Initialize();
            paddle.Initialize();
            grip.Initialize();
            if (bumper != null)
            {
                bumper.ManualStepping = true;
                bumper.Initialize();
            }
            for (int i = 0; i < this.props.Length; i++)
            {
                this.props[i].ManualStepping = true;
                this.props[i].Initialize();
            }
            Water = WaterQuery.Flat(waterLevel);
        }

        /// <summary>Make the rig for an instance of the boat prefab living in <paramref name="scene"/>.</summary>
        public static PaddleScenarioRig Create(GameObject instance, PhysicsScene scene, StrokeGeometry geometry, float waterLevel)
        {
            return new PaddleScenarioRig(instance, instance.GetComponentInChildren<BoatBody>(),
                instance.GetComponentInChildren<BoatBumper>(), instance.GetComponentInChildren<PaddleBody>(),
                instance.GetComponentInChildren<PaddleGrip>(), instance.GetComponentsInChildren<FloatingProp>(), scene,
                geometry, waterLevel);
        }

        public GameObject Root { get; }
        public BoatBody Boat { get; }
        public BoatBumper Bumper { get; }
        public PaddleBody Paddle { get; }
        public PaddleGrip Grip { get; }
        public StrokeScript Script { get; }
        public float WaterLevel { get; }

        /// <summary>Simulated time since the rig was made, s.</summary>
        public float Time => (float)time;

        /// <summary>The water every body of the rig floats in (default: flat at the water level).</summary>
        public WaterQuery Water
        {
            get => Boat.Water;
            set
            {
                Boat.Water = value;
                Paddle.Water = value;
                for (int i = 0; i < props.Length; i++)
                {
                    props[i].Water = value;
                }
            }
        }

        // Running statistics since ResetStatistics.
        public float MaxSpeed { get; private set; }
        public float MaxForwardSpeed { get; private set; }
        public float MaxAbsYawRate { get; private set; }
        public float MaxAbsRoll { get; private set; }
        public float MaxAbsPitch { get; private set; }
        /// <summary>Largest forward acceleration / deceleration of the speed, averaged over 0.1 s, m/s².</summary>
        public float MaxAcceleration { get; private set; }
        public float MaxDeceleration { get; private set; }
        /// <summary>Heading change since the reset, degrees (unwrapped, positive to starboard).</summary>
        public float HeadingChange { get; private set; }
        public float SumAbsYawRate { get; private set; }
        public float SumForwardSpeed { get; private set; }
        public int Steps { get; private set; }

        public void ResetStatistics()
        {
            MaxSpeed = 0f;
            MaxForwardSpeed = 0f;
            MaxAbsYawRate = 0f;
            MaxAbsRoll = 0f;
            MaxAbsPitch = 0f;
            MaxAcceleration = 0f;
            MaxDeceleration = 0f;
            HeadingChange = 0f;
            SumAbsYawRate = 0f;
            SumForwardSpeed = 0f;
            Steps = 0;
            windowCount = 0;
            windowHead = 0;
        }

        /// <summary>Start scripted paddling with <paramref name="pattern"/>.</summary>
        /// <summary>Put the boat somewhere else (scenario setup); the paddle keeps its place relative to the boat.</summary>
        public void MoveBoat(Vector3 position, Quaternion rotation)
        {
            Rigidbody body = Boat.Body;
            Rigidbody paddle = Paddle.Body;
            Quaternion delta = rotation * Quaternion.Inverse(body.rotation);
            paddle.position = position + delta * (paddle.position - body.position);
            paddle.rotation = delta * paddle.rotation;
            paddle.linearVelocity = delta * paddle.linearVelocity;
            paddle.angularVelocity = delta * paddle.angularVelocity;
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = delta * body.linearVelocity;
            body.angularVelocity = delta * body.angularVelocity;
        }

        public void Begin(StrokeParams pattern)
        {
            Script.Begin(pattern);
            driving = true;
        }

        /// <summary>Stop paddling; the hands keep holding the paddle with the blade in the air.</summary>
        public void StopPaddling()
        {
            Script.Stop();
        }

        /// <summary>Advance <paramref name="seconds"/> with steps of <paramref name="dt"/>.</summary>
        public void Run(float seconds, float dt)
        {
            int n = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < n; i++)
            {
                Step(dt);
            }
        }

        /// <summary>One fixed step of script, forces and simulation.</summary>
        public void Step(float dt)
        {
            float waterTime = WaterTime.Wrap(time);
            Rigidbody body = Boat.Body;
            if (driving)
            {
                Quaternion frame = Quaternion.Euler(0f, RigPoseMath.Yaw(body.rotation), 0f);
                Vector3 origin = body.position;
                origin.y = WaterLevel;
                Vector3 blade = origin + frame * Script.BladeCenter;
                Vector3 through = body.GetPointVelocity(blade);
                WaterQuery water = Water;
                if (water != null)
                {
                    water.Sample(blade.x, blade.z, waterTime, out WaterPoint w);
                    through -= w.Velocity;
                }
                Script.Advance(dt, Quaternion.Inverse(frame) * through);
                Pose left = new Pose(origin + frame * Script.LeftHand.position, frame * Script.LeftHand.rotation);
                Pose right = new Pose(origin + frame * Script.RightHand.position, frame * Script.RightHand.rotation);
                if (!snapped)
                {
                    Grip.SnapPaddleToHands(left, right);
                    snapped = true;
                }
                Grip.DriveHands(left, right);
            }
            Grip.Step(dt);
            Paddle.Step(dt, waterTime);
            Boat.Step(dt, waterTime);
            if (Bumper != null)
            {
                Bumper.Step(dt);
            }
            for (int i = 0; i < props.Length; i++)
            {
                props[i].Step(dt, waterTime);
            }
            scene.Simulate(dt);
            time += dt;
            Sample(dt);
        }

        private void Sample(float dt)
        {
            float speed = Boat.Speed;
            float forward = Boat.ForwardSpeed;
            float yaw = Boat.YawRate;
            MaxSpeed = Mathf.Max(MaxSpeed, speed);
            MaxForwardSpeed = Mathf.Max(MaxForwardSpeed, forward);
            MaxAbsYawRate = Mathf.Max(MaxAbsYawRate, Mathf.Abs(yaw));
            MaxAbsRoll = Mathf.Max(MaxAbsRoll, Mathf.Abs(Boat.Roll));
            MaxAbsPitch = Mathf.Max(MaxAbsPitch, Mathf.Abs(Boat.Pitch));
            HeadingChange += yaw * dt;
            SumAbsYawRate += Mathf.Abs(yaw);
            SumForwardSpeed += forward;
            Steps++;

            // Acceleration of the speed over a 0.1 s window (single-step values are solver noise).
            int window = Mathf.Clamp(Mathf.RoundToInt(0.1f / dt), 1, WindowCapacity - 1);
            speedWindow[windowHead] = speed;
            if (windowCount >= window)
            {
                int old = (windowHead - window + WindowCapacity) % WindowCapacity;
                float a = (speed - speedWindow[old]) / (window * dt);
                MaxAcceleration = Mathf.Max(MaxAcceleration, a);
                MaxDeceleration = Mathf.Max(MaxDeceleration, -a);
            }
            windowHead = (windowHead + 1) % WindowCapacity;
            windowCount++;
        }
    }
}
