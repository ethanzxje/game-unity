using MyVrGame.Boat;
using MyVrGame.Water;
using Unity.Profiling;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Rigidbody bridge of the single-blade paddle (08-architecture.md): every fixed step it samples the shared
    /// water at 3 points along the blade and applies <see cref="BladeForces"/> there — on the paddle, never on the
    /// hull (closed system: the boat feels the stroke only through the hand joints of <see cref="PaddleGrip"/>).
    /// The force is applied as implicit damper drives (one joint to the world per sample, damper = the linearised
    /// blade force): a 0.9 kg paddle with ρ·C·A·v ≈ 300 N·s/m of water damping is unstable with explicit forces at
    /// 1/72 s, and stays exact and stable this way.
    /// Paddle frame: origin at the blade tip, +Y along the shaft to the top grip, +Z the blade normal.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PaddleBody : MonoBehaviour
    {
        /// <summary>Sample points per blade (02-gameplay.md rule 1).</summary>
        public const int Samples = 3;

        private static readonly ProfilerMarker BladeMarker = new ProfilerMarker("Paddle.Blade");

        [SerializeField] private PaddleTuning tuning;
        [SerializeField] private WaterAnchor waterAnchor;
        [Tooltip("The boat hull frame (tells which side the blade is on).")]
        [SerializeField] private Transform boat;
        [SerializeField] private BladeEnteredWaterEventChannel bladeEnteredWater;
        [SerializeField] private StrokeCompletedEventChannel strokeCompleted;

        private readonly ConfigurableJoint[] bladeJoints = new ConfigurableJoint[Samples];
        private Rigidbody body;
        private BladeParams bladeParams;
        private WaterQuery waterOverride;
        [System.NonSerialized] private bool initialized;
        private bool inWater;
        private float strokeImpulse;
        private BoatSide strokeSide;

        /// <summary>See <see cref="BoatBody.ManualStepping"/>.</summary>
        public bool ManualStepping { get; set; }

        public Rigidbody Body => body;
        public PaddleTuning Tuning => tuning;

        public WaterQuery Water
        {
            get => waterOverride != null ? waterOverride : (waterAnchor != null ? waterAnchor.Query : null);
            set => waterOverride = value;
        }

        /// <summary>True while any part of the blade is under water.</summary>
        public bool InWater => inWater;

        /// <summary>Water force on the blade in the last step, N (world).</summary>
        public Vector3 BladeForce { get; private set; }

        /// <summary>Largest submerged fraction of the blade samples in the last step (0..1).</summary>
        public float Submerged { get; private set; }

        /// <summary>Blade centre in the paddle frame.</summary>
        public Vector3 BladeCenterLocal => new Vector3(0f, tuning.BladeLength * 0.5f, 0f);

        /// <summary>Use another tuning asset (tuning runs).</summary>
        public void SetTuning(PaddleTuning value)
        {
            tuning = value;
            initialized = false;
            Initialize();
        }

        /// <summary>Set up the rigidbody and the blade joints. Idempotent; called by <c>Awake</c> and by harnesses.</summary>
        public void Initialize()
        {
            if (initialized || tuning == null)
            {
                return;
            }
            body = GetComponent<Rigidbody>();
            // Always dynamic: PhysX has no joint between a kinematic body and the world, so the blade joints (and the
            // centre of mass) only exist on a dynamic body. Unheld, PaddleGrip clamps it in the holder instead.
            body.isKinematic = false;
            body.mass = tuning.Mass;
            body.useGravity = true;
            body.linearDamping = 0f;
            body.angularDamping = 0.05f;
            body.centerOfMass = new Vector3(0f, tuning.CenterOfMassY, 0f);
            body.inertiaTensor = tuning.Inertia;
            body.inertiaTensorRotation = Quaternion.identity;
            body.maxAngularVelocity = 50f;
            body.solverIterations = tuning.SolverIterations;
            body.solverVelocityIterations = tuning.SolverVelocityIterations;
            bladeParams = tuning.ToBladeParams(Samples);
            // Joints that survived a script reload in Play mode are reused, not doubled.
            int found = 0;
            foreach (ConfigurableJoint existing in GetComponents<ConfigurableJoint>())
            {
                if (existing.connectedBody == null && found < Samples)
                {
                    bladeJoints[found++] = existing;
                }
            }
            for (int i = 0; i < Samples; i++)
            {
                if (bladeJoints[i] == null && tuning.ImplicitBladeDrive)
                {
                    ConfigurableJoint j = gameObject.AddComponent<ConfigurableJoint>();
                    j.autoConfigureConnectedAnchor = false;
                    j.anchor = SampleLocal(i);
                    j.axis = Vector3.forward;         // joint x = blade normal
                    j.secondaryAxis = Vector3.up;     // joint y = shaft
                    bladeJoints[i] = j;
                }
                if (bladeJoints[i] != null)
                {
                    SetDamping(bladeJoints[i], 0f, 0f);
                }
            }
            initialized = true;
        }

        /// <summary>
        /// True while the paddle lies in its holder inside the boat: the blade is then below the waterline but in
        /// air (inside the hull), so it takes no water force.
        /// </summary>
        public bool Stowed { get; set; }

        /// <summary>One physics step of the blade at water time <paramref name="waterTime"/> (s, wrapped).</summary>
        public void Step(float dt, float waterTime)
        {
            if (!initialized)
            {
                Initialize();
                if (!initialized)
                {
                    return;
                }
            }
            BladeMarker.Begin();
            WaterQuery water = Water;
            Vector3 total = Vector3.zero;
            float maxSubmerged = 0f;
            float entrySpeed = 0f;
            bool live = water != null && !Stowed;
            Vector3 position = body.position;
            Quaternion rotation = body.rotation;
            Vector3 normal = rotation * Vector3.forward;
            float segment = tuning.BladeLength / Samples;
            for (int i = 0; i < Samples; i++)
            {
                float normalDamping = 0f;
                float tangentDamping = 0f;
                if (live)
                {
                    Vector3 point = position + rotation * SampleLocal(i);
                    float yLow = (position + rotation * new Vector3(0f, segment * i, 0f)).y;
                    float yHigh = (position + rotation * new Vector3(0f, segment * (i + 1), 0f)).y;
                    water.Sample(point.x, point.z, waterTime, out WaterPoint w);
                    float submerged = BladeForces.SubmergedFraction(w.SurfaceY, yLow, yHigh);
                    if (submerged > 0f)
                    {
                        Vector3 velocity = body.GetPointVelocity(point);
                        BladeForces.Compute(normal, velocity, w.Velocity, submerged, bladeParams, out BladeSample s);
                        total += s.Force;
                        normalDamping = s.NormalDamping;
                        tangentDamping = s.TangentDamping;
                        if (submerged > maxSubmerged)
                        {
                            maxSubmerged = submerged;
                            entrySpeed = (velocity - w.Velocity).magnitude;
                        }
                        if (bladeJoints[i] == null)
                        {
                            body.AddForceAtPosition(s.Force, point);
                        }
                        else
                        {
                            // Drive target = the water's velocity in the joint frame (normal, shaft, width).
                            Vector3 flow = Quaternion.Inverse(rotation) * w.Velocity;
                            bladeJoints[i].targetVelocity = new Vector3(flow.z, flow.y, -flow.x) * DriveVelocitySign;
                        }
                    }
                }
                if (bladeJoints[i] != null)
                {
                    // The drive force acts at the WORLD-side joint frame (measured: with that frame metres away the
                    // damper only spins the paddle), so that frame rides on the sample point.
                    bladeJoints[i].connectedAnchor = position + rotation * SampleLocal(i);
                    SetDamping(bladeJoints[i], normalDamping, tangentDamping);
                }
            }
            BladeForce = total;
            Submerged = maxSubmerged;

            bool nowIn = maxSubmerged > 0f;
            if (nowIn)
            {
                strokeImpulse += total.magnitude * dt;
            }
            if (nowIn && !inWater)
            {
                strokeSide = CurrentSide(position + rotation * BladeCenterLocal);
                strokeImpulse = 0f;
                if (bladeEnteredWater != null)
                {
                    bladeEnteredWater.Raise(new BladeEnteredWater(strokeSide, entrySpeed, Time.frameCount));
                }
            }
            else if (!nowIn && inWater && strokeCompleted != null)
            {
                strokeCompleted.Raise(new StrokeCompleted(strokeSide, strokeImpulse, Time.frameCount));
            }
            inWater = nowIn;
            BladeMarker.End();
        }

        /// <summary>Unity drives the joint towards MINUS the target velocity (measured: target +1 on x gives −1 m/s).</summary>
        private const float DriveVelocitySign = -1f;

        private Vector3 SampleLocal(int i)
        {
            return new Vector3(0f, tuning.BladeLength * (i + 0.5f) / Samples, 0f);
        }

        private BoatSide CurrentSide(Vector3 bladeWorld)
        {
            if (boat == null)
            {
                return BoatSide.Right;
            }
            return Vector3.Dot(bladeWorld - boat.position, boat.right) >= 0f ? BoatSide.Right : BoatSide.Left;
        }

        private static void SetDamping(ConfigurableJoint joint, float normalDamping, float tangentDamping)
        {
            JointDrive n = default;
            n.positionDamper = normalDamping;
            n.maximumForce = float.MaxValue;
            JointDrive t = default;
            t.positionDamper = tangentDamping;
            t.maximumForce = float.MaxValue;
            joint.xDrive = n;
            joint.yDrive = t;
            joint.zDrive = t;
        }

        private void Awake()
        {
            Initialize();
        }

        private void FixedUpdate()
        {
            if (!ManualStepping)
            {
                Step(Time.fixedDeltaTime, WaterTime.Wrap(Time.fixedTimeAsDouble));
            }
        }
    }
}
