using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Soft contact of the hull against rocks, walls and props (07-comfort.md: collision deceleration ≤ 3 m/s²,
    /// "bumper collider + damping, no instant stop"): probe points on the hull look for the closest obstacle surface;
    /// once stopping in the remaining gap needs the engage deceleration, the boat is braked with that constant
    /// deceleration (<see cref="BumperMath"/>) down to the touch speed the contact may take in one step, the obstacle
    /// gets the opposite force. Only ever opposes the closing
    /// speed; the force acts at the centre of mass so a bump does not spin the boat (yaw comfort).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BoatBumper : MonoBehaviour
    {
        private const int MaxColliders = 16;

        [SerializeField] private BoatTuning tuning;
        [Tooltip("Hull perimeter points in the hull frame (bow, stern, sides).")]
        [SerializeField] private Vector3[] probes = new Vector3[0];
        [Tooltip("Layers the bumper reacts to (static world and props).")]
        [SerializeField] private LayerMask obstacles = ~0;
        [Tooltip("Radius around the boat origin searched for obstacles, m.")]
        [SerializeField] private float searchRadius = 3.5f;
        [SerializeField] private BoatCollidedEventChannel boatCollided;

        private readonly Collider[] buffer = new Collider[MaxColliders];
        private Rigidbody body;
        private bool engaged;
        [System.NonSerialized] private bool initialized;

        /// <summary>See <see cref="BoatBody.ManualStepping"/>.</summary>
        public bool ManualStepping { get; set; }

        /// <summary>True while the bumper is braking.</summary>
        public bool Engaged => engaged;

        /// <summary>Deceleration applied in the last step, m/s².</summary>
        public float LastDeceleration { get; private set; }

        public void Initialize()
        {
            if (initialized || tuning == null)
            {
                return;
            }
            body = GetComponent<Rigidbody>();
            initialized = true;
        }

        public void Step(float dt)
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
            LastDeceleration = 0f;
            if (body.isKinematic)
            {
                // Moored boat (BoatBody.SetMoored): it cannot be braked and nobody is aboard to feel a bump; whatever
                // drifts into it is stopped by the contact solver.
                engaged = false;
                return;
            }
            Vector3 origin = body.position;
            Quaternion rotation = body.rotation;
            // The scene is read every step, never cached: an instance made in one scene and moved to another (additive
            // content scenes, scenes with their own physics) must look for obstacles where it lives now.
            PhysicsScene physicsScene = gameObject.scene.GetPhysicsScene();
            int count = physicsScene.OverlapSphere(origin, searchRadius, buffer, obstacles, QueryTriggerInteraction.Ignore);
            float worst = 0f;
            float worstClosing = 0f;
            float worstMass = 0f;
            Vector3 worstDirection = Vector3.zero;
            Vector3 worstPoint = Vector3.zero;
            Rigidbody worstOther = null;
            Vector3 velocity = body.linearVelocity;
            // Under this closing speed the contact itself may finish the stop: one solver step of it stays inside the
            // comfort limit (slow approaches still touch).
            float touchSpeed = BumperMath.TouchSpeed(tuning.BumperTouchDeceleration, dt);
            for (int c = 0; c < count; c++)
            {
                Collider col = buffer[c];
                Rigidbody other = col.attachedRigidbody;
                if (other == body)
                {
                    continue;
                }
                MeshCollider mesh = col as MeshCollider;
                bool canClosest = mesh == null || mesh.convex;
                Vector3 otherVelocity = other != null && !other.isKinematic ? other.linearVelocity : Vector3.zero;
                for (int i = 0; i < probes.Length; i++)
                {
                    Vector3 probe = origin + rotation * probes[i];
                    Vector3 closest = canClosest ? col.ClosestPoint(probe) : col.bounds.ClosestPoint(probe);
                    Vector3 d = closest - probe;
                    d.y = 0f;
                    float distance = d.magnitude;
                    if (distance < 1e-4f)
                    {
                        continue; // touching or inside: the contact solver owns it
                    }
                    Vector3 direction = d / distance;
                    Vector3 relative = velocity - otherVelocity;
                    float closing = relative.x * direction.x + relative.z * direction.z;
                    float required = BumperMath.RequiredDeceleration(closing, distance, tuning.BumperSkin, touchSpeed);
                    if (required > worst)
                    {
                        worst = required;
                        worstClosing = closing;
                        worstDirection = direction;
                        worstPoint = closest;
                        worstOther = other != null && !other.isKinematic ? other : null;
                        worstMass = worstOther != null ? worstOther.mass : 0f;
                    }
                }
            }

            float brake = BumperMath.BrakeDeceleration(worst, worstClosing, tuning.BumperEngageDeceleration,
                tuning.BumperMaxDeceleration, engaged, dt, touchSpeed);
            if (brake <= 0f)
            {
                engaged = false;
                return;
            }
            // Against a free body both share the force through the reduced mass.
            float reduced = worstOther != null ? body.mass * worstMass / (body.mass + worstMass) : body.mass;
            Vector3 push = worstDirection * (reduced * brake);
            body.AddForce(-push);
            if (worstOther != null)
            {
                worstOther.AddForce(push);
            }
            LastDeceleration = reduced * brake / body.mass;
            if (!engaged)
            {
                engaged = true;
                if (boatCollided != null)
                {
                    boatCollided.Raise(new BoatCollision(reduced * worstClosing, worstPoint, Time.frameCount));
                }
            }
        }

        private void Awake()
        {
            Initialize();
        }

        private void FixedUpdate()
        {
            if (!ManualStepping)
            {
                Step(Time.fixedDeltaTime);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (boatCollided != null && collision.contactCount > 0)
            {
                boatCollided.Raise(new BoatCollision(collision.impulse.magnitude, collision.GetContact(0).point, Time.frameCount));
            }
        }
    }
}
