using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Scripted-scenario harness (02-gameplay.md "Rowing", test seam): owns the fixed step of one boat + two oars in
    /// its own physics scene. Each <see cref="Step"/>: the <see cref="RowingScript"/> makes the hand points →
    /// <c>OarRig.DriveHands</c> → hand drives, blades, hull and bumper apply their forces → the physics scene
    /// simulates one step. Deterministic and faster than real time; no allocation per step. Keeps the running
    /// statistics the acceptance table needs.
    /// </summary>
    public sealed class RowingScenarioRig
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

        public RowingScenarioRig(GameObject root, BoatBody boat, BoatBumper bumper, OarRig oars, FloatingProp[] props,
            PhysicsScene scene, float waterLevel)
        {
            Root = root;
            Boat = boat;
            Bumper = bumper;
            Oars = oars;
            this.props = props ?? new FloatingProp[0];
            this.scene = scene;
            WaterLevel = waterLevel;
            boat.ManualStepping = true;
            oars.ManualStepping = true;
            // The stroke table's hand paths lower and raise the blades themselves: rowed as written.
            oars.Style = MyVrGame.Core.Settings.RowingStyle.Realistic;
            boat.Initialize();
            oars.Initialize();
            Left = oars.Oar(Hand.Left);
            Right = oars.Oar(Hand.Right);
            Left.ManualStepping = true;
            Right.ManualStepping = true;
            OarGeometry g = oars.Geometry(Hand.Right);
            Script = new RowingScript(oars.Geometry(Hand.Left), g, RowerGeometry.Default(g.Pin.y));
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
        public static RowingScenarioRig Create(GameObject instance, PhysicsScene scene, float waterLevel)
        {
            return new RowingScenarioRig(instance, instance.GetComponentInChildren<BoatBody>(),
                instance.GetComponentInChildren<BoatBumper>(), instance.GetComponentInChildren<OarRig>(),
                instance.GetComponentsInChildren<FloatingProp>(), scene, waterLevel);
        }

        public GameObject Root { get; }
        public BoatBody Boat { get; }
        public BoatBumper Bumper { get; }
        public OarRig Oars { get; }
        public OarBody Left { get; }
        public OarBody Right { get; }
        public RowingScript Script { get; }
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
                Left.Water = value;
                Right.Water = value;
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

        /// <summary>Put the boat somewhere else (scenario setup); the oars keep their place relative to the boat.</summary>
        public void MoveBoat(Vector3 position, Quaternion rotation)
        {
            Rigidbody body = Boat.Body;
            Quaternion delta = rotation * Quaternion.Inverse(body.rotation);
            MoveWith(Left.Body, body, position, delta);
            MoveWith(Right.Body, body, position, delta);
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = delta * body.linearVelocity;
            body.angularVelocity = delta * body.angularVelocity;
        }

        private static void MoveWith(Rigidbody oar, Rigidbody boat, Vector3 position, Quaternion delta)
        {
            oar.position = position + delta * (oar.position - boat.position);
            oar.rotation = delta * oar.rotation;
            oar.linearVelocity = delta * oar.linearVelocity;
            oar.angularVelocity = delta * oar.angularVelocity;
        }

        /// <summary>Start scripted rowing with <paramref name="pattern"/>.</summary>
        public void Begin(in RowingStroke pattern)
        {
            Script.Begin(pattern);
            driving = true;
            snapped = false;
        }

        /// <summary>Stop rowing; the hands keep holding the oars with the blades in the air.</summary>
        public void StopRowing()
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
                Vector3 origin = body.position;
                Quaternion frame = body.rotation;
                Quaternion inverse = Quaternion.Inverse(frame);
                WaterQuery water = Water;
                Script.Advance(dt, Through(Hand.Left, body, origin, frame, inverse, water, waterTime),
                    Through(Hand.Right, body, origin, frame, inverse, water, waterTime));
                if (!snapped)
                {
                    Oars.SnapOars(Script.Sweep(Hand.Left), Script.Lift(Hand.Left), Script.Sweep(Hand.Right), Script.Lift(Hand.Right));
                    snapped = true;
                }
                Oars.DriveHands(origin + frame * Script.HandPoint(Hand.Left), origin + frame * Script.HandPoint(Hand.Right));
            }
            Oars.Step(dt);
            Left.Step(dt, waterTime);
            Right.Step(dt, waterTime);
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

        // Velocity of the boat at the scripted blade point relative to the water there, boat frame.
        private Vector3 Through(Hand hand, Rigidbody body, Vector3 origin, Quaternion frame, Quaternion inverse,
            WaterQuery water, float waterTime)
        {
            Vector3 blade = origin + frame * Script.BladePoint(hand);
            Vector3 through = body.GetPointVelocity(blade);
            if (water != null)
            {
                water.Sample(blade.x, blade.z, waterTime, out WaterPoint w);
                through -= w.Velocity;
            }
            return inverse * through;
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
