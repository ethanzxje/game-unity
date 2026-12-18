using System.Collections.Generic;
using MyVrGame.Water;
using Unity.Profiling;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Rigidbody bridge of the boat (08-architecture.md): every fixed step it samples the shared water, asks
    /// <see cref="HullForces"/> for buoyancy and drag on the hull proxy and applies them with gravity. Nothing else
    /// pushes the boat (closed system): the oars' reaction arrives through the oarlock and hand joints of <c>OarRig</c>.
    /// Test seams: <see cref="Speed"/>, <see cref="YawRate"/>, <see cref="Pose"/>; <see cref="ManualStepping"/> +
    /// <see cref="Step"/> let scripted scenarios advance the physics themselves.
    /// <see cref="SetMoored"/> ties the boat up while the player is ashore: it holds its pose until released.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BoatBody : MonoBehaviour
    {
        private static readonly ProfilerMarker HullMarker = new ProfilerMarker("Boat.Hull");

        // Scratch for SetMoored (joints on the boat); filled and cleared inside one call, never per step.
        private static readonly List<Joint> JointScratch = new List<Joint>(4);

        [SerializeField] private BoatTuning tuning;
        [Tooltip("Closed hull proxy, ≤ 200 triangles, readable (11-open-questions.md).")]
        [SerializeField] private Mesh hullProxy;
        [SerializeField] private WaterAnchor waterAnchor;

        private Rigidbody body;
        private HullForces hull;
        private BoatLimits limits;
        private HullDrag drag;
        private HullResult last;
        private WaterQuery waterOverride;
        [System.NonSerialized] private bool initialized;
        private bool wasClamped;
        private bool moored;

        /// <summary>When true, <c>FixedUpdate</c> does nothing and the owner calls <see cref="Step"/> (scripted scenarios).</summary>
        public bool ManualStepping { get; set; }

        public Rigidbody Body => body;
        public BoatTuning Tuning => tuning;

        /// <summary>
        /// True while the boat is tied up (<see cref="SetMoored"/>): the body is kinematic, holds its pose and gets no
        /// hull, water or limit pass; <see cref="Speed"/> and <see cref="YawRate"/> read 0, <see cref="LastHull"/> is empty.
        /// </summary>
        public bool Moored => moored;

        /// <summary>
        /// Tie the boat up or cast it off (02-gameplay.md 4b "On foot": the player ashore finds the boat where it was left).
        /// Moored: velocities are zeroed, the body becomes kinematic at its current physics pose and <see cref="Step"/>
        /// does nothing, with <c>FixedUpdate</c> stepping and with <see cref="ManualStepping"/> alike; bodies jointed
        /// to the boat (the oars) keep their motion relative to it, so stopping the boat does not swing them.
        /// Released: dynamic again from rest (no impulse); the hull forces resume with the next step.
        /// Idempotent; may be called before <see cref="Initialize"/> (applied when the body is set up).
        /// </summary>
        public void SetMoored(bool value)
        {
            if (moored == value)
            {
                return;
            }
            moored = value;
            Initialize();
            if (initialized)
            {
                ApplyMoored();
            }
        }

        /// <summary>Water used by the hull: the override (tests) or the scene's registered water; null = none loaded.</summary>
        public WaterQuery Water
        {
            get => waterOverride != null ? waterOverride : (waterAnchor != null ? waterAnchor.Query : null);
            set => waterOverride = value;
        }

        /// <summary>Horizontal speed, m/s.</summary>
        public float Speed
        {
            get
            {
                Vector3 v = body.linearVelocity;
                return Mathf.Sqrt(v.x * v.x + v.z * v.z);
            }
        }

        /// <summary>Speed along the bow direction (level), m/s; negative = moving astern.</summary>
        public float ForwardSpeed
        {
            get
            {
                Vector3 f = body.rotation * Vector3.forward;
                float len = Mathf.Sqrt(f.x * f.x + f.z * f.z);
                Vector3 v = body.linearVelocity;
                return len > 1e-5f ? (v.x * f.x + v.z * f.z) / len : 0f;
            }
        }

        /// <summary>Yaw rate, °/s (positive = bow turns to starboard).</summary>
        public float YawRate => body.angularVelocity.y * Mathf.Rad2Deg;

        /// <summary>Heading, degrees (-180..180].</summary>
        public float Heading => RigPoseMath.Yaw(body.rotation);

        /// <summary>Roll, degrees (positive = starboard side up).</summary>
        public float Roll => Mathf.Asin(Mathf.Clamp((body.rotation * Vector3.right).y, -1f, 1f)) * Mathf.Rad2Deg;

        /// <summary>Pitch, degrees (positive = bow up).</summary>
        public float Pitch => Mathf.Asin(Mathf.Clamp((body.rotation * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg;

        /// <summary>Physics pose of the hull frame.</summary>
        public Pose Pose => new Pose(body.position, body.rotation);

        /// <summary>Result of the last hull pass (draft, wetted area, forces).</summary>
        public HullResult LastHull => last;

        /// <summary>Steps in which the <see cref="BoatLimits"/> safety net had to clamp (0 when tuning holds the limits).</summary>
        public int LimitClampCount => limits != null ? limits.ClampCount : 0;

        /// <summary>
        /// Extra yaw damping of the hull for the next step, N·m·s/rad (0 = none): the course assist of easy rowing
        /// (02-gameplay.md "Rowing"), set every step by the oar rig while both oars push together. It only resists
        /// turning, like a deeper keel; it never drives the boat.
        /// </summary>
        public float AssistYawDamping { get; set; }

        /// <summary>
        /// Easy rowing: multiplier 0..1 on the hull's surge (forward) water drag, so the boat glides further between
        /// relaxed pushes. 1 = the real hull. Set every step by the oar rig.
        /// </summary>
        public float SurgeDragScale { get; set; } = 1f;

        /// <summary>Use another tuning asset (tuning runs); re-applies mass, inertia and coefficients.</summary>
        public void SetTuning(BoatTuning value)
        {
            tuning = value;
            initialized = false;
            Initialize();
        }

        /// <summary>Set up the rigidbody and the hull buffers. Idempotent; called by <c>Awake</c> and by harnesses.</summary>
        public void Initialize()
        {
            if (initialized || tuning == null || hullProxy == null)
            {
                return;
            }
            body = GetComponent<Rigidbody>();
            body.mass = tuning.Mass;
            body.useGravity = false; // weight is applied with the water forces, so a boat without water does not fall
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.centerOfMass = tuning.CenterOfMass;
            body.inertiaTensor = tuning.Inertia;
            body.inertiaTensorRotation = Quaternion.identity;
            body.maxAngularVelocity = 7f;
            if (hull == null || hull.Mesh == null)
            {
                hull = new HullForces(HullMesh.FromArrays(hullProxy.vertices, hullProxy.triangles));
            }
            limits = new BoatLimits(tuning.MaxSpeed, tuning.MaxYawRateDegrees);
            drag = tuning.ToHullDrag();
            initialized = true;
            if (moored)
            {
                ApplyMoored();
            }
        }

        // Bring the rigidbody in line with the moored flag. Velocities are only ever written while the body is
        // dynamic (Unity warns about velocity writes on a kinematic body).
        private void ApplyMoored()
        {
            if (moored)
            {
                if (!body.isKinematic)
                {
                    // The boat's frame stops: take its motion out of the bodies jointed to it (the oars on their
                    // oarlocks), so they keep their motion relative to the boat instead of being yanked by the joints.
                    GetComponents(JointScratch);
                    for (int i = 0; i < JointScratch.Count; i++)
                    {
                        Rigidbody other = JointScratch[i].connectedBody;
                        if (other != null && other != body && !other.isKinematic)
                        {
                            other.linearVelocity -= body.GetPointVelocity(other.worldCenterOfMass);
                            other.angularVelocity -= body.angularVelocity;
                        }
                    }
                    JointScratch.Clear();
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                }
                last = default;
                wasClamped = false;
            }
            else if (body.isKinematic)
            {
                body.isKinematic = false;
                // Same mass properties as before mooring, whatever the engine did with them meanwhile.
                body.centerOfMass = tuning.CenterOfMass;
                body.inertiaTensor = tuning.Inertia;
                body.inertiaTensorRotation = Quaternion.identity;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.WakeUp();
            }
        }

        /// <summary>One physics step of the hull at water time <paramref name="waterTime"/> (s, wrapped).</summary>
        public void Step(float dt, float waterTime)
        {
            if (!initialized)
            {
                // Also after a script reload in Play mode: plain C# state is gone, Awake does not run again.
                Initialize();
                if (!initialized)
                {
                    return;
                }
            }
            if (moored)
            {
                // Tied up: the kinematic body holds its pose; no forces, no velocity writes.
                last = default;
                return;
            }
            WaterQuery water = Water;
            if (water == null)
            {
                last = default;
                return;
            }
            HullMarker.Begin();
            HullDrag stepDrag = drag;
            float glide = Mathf.Clamp(SurgeDragScale, 0.1f, 1f);
            stepDrag.Linear.z *= glide;
            stepDrag.Quadratic.z *= glide;
            Vector3 v = body.linearVelocity;
            Vector3 w = body.angularVelocity;
            // A pivot out of a fast stroke can overshoot before the next step's safety clamp.
            // Ease into the last 15% of the yaw range without changing surge or ordinary steering.
            float yawLimit = tuning.MaxYawRateDegrees * Mathf.Deg2Rad;
            stepDrag.AngularLinear.y *= 1f + Mathf.InverseLerp(.85f * yawLimit, yawLimit, Mathf.Abs(w.y));
            hull.Compute(body.position, body.rotation, body.worldCenterOfMass, v, w, water, waterTime, stepDrag, out last);
            body.AddForce(last.Force + new Vector3(0f, -tuning.Gravity * body.mass, 0f));
            body.AddTorque(last.Torque);
            if (AssistYawDamping > 0f)
            {
                // Implicit form (stable for any damping at this step): torque that removes the share c·dt/(I + c·dt).
                float inertia = body.inertiaTensor.y;
                body.AddTorque(new Vector3(0f, -AssistYawDamping * w.y * inertia / (inertia + AssistYawDamping * dt), 0f));
            }

            bool clamped = limits.Apply(ref v, ref w);
            if (clamped)
            {
                body.linearVelocity = v;
                body.angularVelocity = w;
                if (!wasClamped)
                {
                    ReportClamp();
                }
            }
            wasClamped = clamped;
            HullMarker.End();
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

        // Logged once per clamp episode (rising edge), never per frame.
        private void ReportClamp()
        {
            Debug.LogWarning("BoatLimits clamped the boat (speed or yaw rate over the comfort limit): tuning should hold these limits.", this);
        }
    }
}
