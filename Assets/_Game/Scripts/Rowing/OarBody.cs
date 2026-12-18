using MyVrGame.Boat;
using MyVrGame.Water;
using Unity.Profiling;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Rigidbody bridge of one oar (08-architecture.md): every fixed step it samples the shared water at 3 points
    /// along the blade and applies <see cref="BladeForces"/> there — on the oar, never on the hull (closed system: the
    /// boat feels the stroke through the oarlock joint and the hand drive of <see cref="OarRig"/>).
    /// The force is applied as implicit damper drives (one joint to the world per sample, damper = the linearised
    /// blade force): a 2 kg oar with ρ·C·A·v ≈ 200 N·s/m of water damping on a 1.3 m lever is unstable with explicit
    /// forces at 1/72 s, and stays exact and stable this way.
    /// Oar frame (<see cref="OarMath"/>): origin at the oarlock pin, +Y along the shaft to the handle, +Z the blade
    /// normal, +X across the blade.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class OarBody : MonoBehaviour
    {
        /// <summary>Sample points per blade (02-gameplay.md rule 1).</summary>
        public const int Samples = 3;

        private static readonly ProfilerMarker BladeMarker = new ProfilerMarker("Oar.Blade");

        [SerializeField] private OarTuning tuning;
        [SerializeField] private BoatSide side = BoatSide.Right;
        [SerializeField] private WaterAnchor waterAnchor;
        [SerializeField] private BladeEnteredWaterEventChannel bladeEnteredWater;
        [SerializeField] private StrokeCompletedEventChannel strokeCompleted;

        private readonly ConfigurableJoint[] bladeJoints = new ConfigurableJoint[Samples];
        private Rigidbody body;
        private BladeParams bladeParams;
        private WaterQuery waterOverride;
        [System.NonSerialized] private bool initialized;
        private bool inWater;
        private bool reportedMissing;
        private Vector3 assistVelocity;
        private float assistScale = 1f;
        private float sinceEntry;
        private float strokeImpulse;
        private float contactSeconds;

        internal bool Blocked => contactSeconds > 0f;

        // Contact can drop for a few solver steps as a blade slides across a pile.
        private const float ContactHold = .12f;
        private void OnCollisionEnter() => contactSeconds = ContactHold;
        private void OnCollisionStay() => contactSeconds = ContactHold;

        /// <summary>See <see cref="BoatBody.ManualStepping"/>.</summary>
        public bool ManualStepping { get; set; }

        public Rigidbody Body => body;
        public OarTuning Tuning => tuning;

        /// <summary>Which side of the boat this oar is on (its hand is the same side).</summary>
        public BoatSide Side => side;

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

        /// <summary>
        /// Water grip (set every step by <see cref="OarRig"/>; 0 / 1 = real water): <paramref name="grip"/> = share
        /// 0..1 of <paramref name="boatVelocity"/> the blade does not feel — the water at the blade is taken to move
        /// that much with the boat, so a relaxed push still bites at cruise speed. <paramref name="scale"/> multiplies
        /// the blade's normal force. The force still exists only while the blade is in the water and moves through it.
        /// </summary>
        public void SetAssist(float grip, Vector3 boatVelocity, float scale)
        {
            assistVelocity = boatVelocity * Mathf.Clamp01(grip);
            assistScale = scale;
        }

        /// <summary>Blade centre and blade tip in the oar frame.</summary>
        public Vector3 BladeCenterLocal => new Vector3(0f, -(tuning.Outboard - 0.5f * tuning.BladeLength), 0f);
        public Vector3 BladeTipLocal => new Vector3(0f, -tuning.Outboard, 0f);

        /// <summary>Use another tuning asset (tuning runs).</summary>
        public void SetTuning(OarTuning value)
        {
            tuning = value;
            initialized = false;
            Initialize();
        }

        /// <summary>Set up the rigidbody and the blade joints. Idempotent; called by <c>Awake</c> and by harnesses.</summary>
        public void Initialize()
        {
            if (initialized)
            {
                return;
            }
            if (tuning == null)
            {
                if (!reportedMissing)
                {
                    reportedMissing = true;
                    Debug.LogError("OarBody has no OarTuning: the oar gets no water forces.", this);
                }
                return;
            }
            body = GetComponent<Rigidbody>();
            // The boat is interpolated and the rig follows its interpolated pose: the oars must match or they judder.
            body.interpolation = RigidbodyInterpolation.Interpolate;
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
                    j.axis = Vector3.forward;         // joint x = blade normal
                    j.secondaryAxis = Vector3.up;     // joint y = shaft
                    bladeJoints[i] = j;
                }
                if (bladeJoints[i] != null)
                {
                    bladeJoints[i].anchor = SampleLocal(i);
                    SetDamping(bladeJoints[i], 0f, 0f);
                }
            }
            initialized = true;
        }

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
            if (contactSeconds > 0f) contactSeconds -= dt;
            BladeMarker.Begin();
            WaterQuery water = Water;
            Vector3 total = Vector3.zero;
            float maxSubmerged = 0f;
            float entrySpeed = 0f;
            Vector3 position = body.position;
            Quaternion rotation = body.rotation;
            Vector3 normal = rotation * Vector3.forward;
            float segment = tuning.BladeLength / Samples;
            // Half the blade's height: its width stands upright while the oar is level.
            float halfHeight = 0.5f * tuning.BladeWidth * Mathf.Abs((rotation * Vector3.right).y);
            // The step that sees the entry already counts as one step into the ramp.
            float ramp = OarAssist.EntryRamp((inWater ? sinceEntry : 0f) + dt, tuning.AssistEntryRamp);
            // The scale goes in before the blade's pressure cap, so the comfort cap on the force always holds.
            BladeParams stepParams = bladeParams;
            stepParams.NormalCoefficient *= assistScale;
            for (int i = 0; i < Samples; i++)
            {
                float normalDamping = 0f;
                float tangentDamping = 0f;
                float maxForce = float.MaxValue;
                Vector3 point = position + rotation * SampleLocal(i);
                if (water != null)
                {
                    float yA = (position + rotation * new Vector3(0f, -tuning.Outboard + segment * i, 0f)).y;
                    float yB = (position + rotation * new Vector3(0f, -tuning.Outboard + segment * (i + 1), 0f)).y;
                    float yLow = Mathf.Min(yA, yB) - halfHeight;
                    float yHigh = Mathf.Max(yA, yB) + halfHeight;
                    water.Sample(point.x, point.z, waterTime, out WaterPoint w);
                    // Water grip acts in the horizontal plane only.
                    w.Velocity += new Vector3(assistVelocity.x, 0f, assistVelocity.z);
                    float submerged = BladeForces.SubmergedFraction(w.SurfaceY, yLow, yHigh);
                    if (submerged > 0f)
                    {
                        Vector3 velocity = body.GetPointVelocity(point);
                        // The implicit joint uses the solver's next velocity. Bound its force as well as the sampled force.
                        if (stepParams.PressureCap > 0f)
                        {
                            maxForce = stepParams.PressureCap * stepParams.SampleArea * submerged * ramp;
                        }
                        BladeForces.Compute(normal, velocity, w.Velocity, submerged, stepParams, out BladeSample s);
                        if (ramp != 1f)
                        {
                            s.NormalDamping *= ramp;
                            s.TangentDamping *= ramp;
                            s.Force = normal * (-s.NormalDamping * s.NormalSpeed) - (velocity - w.Velocity - normal * s.NormalSpeed) * s.TangentDamping;
                        }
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
                    // damper only spins the oar), so that frame rides on the sample point.
                    bladeJoints[i].connectedAnchor = point;
                    SetDamping(bladeJoints[i], normalDamping, tangentDamping, maxForce);
                }
            }
            BladeForce = total;
            Submerged = maxSubmerged;

            bool nowIn = maxSubmerged > 0f;
            sinceEntry = nowIn ? (inWater ? sinceEntry + dt : dt) : 0f;
            if (nowIn)
            {
                strokeImpulse += total.magnitude * dt;
            }
            if (nowIn && !inWater)
            {
                strokeImpulse = 0f;
                if (bladeEnteredWater != null)
                {
                    bladeEnteredWater.Raise(new BladeEnteredWater(side, entrySpeed, Time.frameCount));
                }
            }
            else if (!nowIn && inWater && strokeCompleted != null)
            {
                strokeCompleted.Raise(new StrokeCompleted(side, strokeImpulse, Time.frameCount));
            }
            inWater = nowIn;
            BladeMarker.End();
        }

        /// <summary>Unity drives the joint towards MINUS the target velocity (measured: target +1 on x gives −1 m/s).</summary>
        private const float DriveVelocitySign = -1f;

        private Vector3 SampleLocal(int i)
        {
            return new Vector3(0f, -tuning.Outboard + tuning.BladeLength * (i + 0.5f) / Samples, 0f);
        }

        private static void SetDamping(ConfigurableJoint joint, float normalDamping, float tangentDamping, float maxForce = float.MaxValue)
        {
            JointDrive n = default;
            n.positionDamper = normalDamping;
            n.maximumForce = maxForce;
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
