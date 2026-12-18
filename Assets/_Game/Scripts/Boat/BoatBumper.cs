using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Soft contact of the hull against rocks, walls and props (07-comfort.md: collision deceleration ≤ 3 m/s²,
    /// "bumper collider + damping, no instant stop"): sweep the convex hull along its path, and probe for moving props;
    /// once stopping in the remaining gap needs the engage deceleration, the boat is braked with that constant
    /// deceleration (<see cref="BumperMath"/>) down to the touch speed the contact may take in one step, the obstacle
    /// gets the opposite force. Only ever opposes the closing
    /// speed; the force acts at the centre of mass so a bump does not spin the boat (yaw comfort).
    /// </summary>
    [DefaultExecutionOrder(10)] // Include the current step's water resistance in the braking budget.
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
        private BoatBody hull;
        private ConfigurableJoint[] oarlocks;
        private bool engaged;
        private Vector3? velocityAfterBrake;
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
            hull = GetComponent<BoatBody>();
            // OarRig installs the pins before this component wakes. Broadside, the blades hit first.
            oarlocks = GetComponents<ConfigurableJoint>();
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
                velocityAfterBrake = null;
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
            // A concave coast can surround open water. Its bounds give neither the gap nor the contact normal.
            Vector3 travel = new Vector3(velocity.x, 0f, velocity.z);
            float speed = travel.magnitude;
            if (count > 0 && speed > touchSpeed)
            {
                Vector3 demand = Vector3.zero;
                for (int i = -1; i < oarlocks.Length; i++)
                {
                    Rigidbody part = i < 0 ? body : oarlocks[i].connectedBody;
                    if (part == null || !part.SweepTest(travel, out RaycastHit hit, searchRadius, QueryTriggerInteraction.Ignore) ||
                        (obstacles.value & (1 << hit.collider.gameObject.layer)) == 0 ||
                        (hit.rigidbody != null && !hit.rigidbody.isKinematic)) continue;
                    Vector3 normal = hit.normal;
                    normal.y = 0f;
                    Vector3 direction = -normal.normalized;
                    float intoSurface = Vector3.Dot(travel, direction);
                    if (intoSurface <= 0f) continue;
                    float closing = intoSurface;
                    if (hit.rigidbody != null)
                    {
                        closing -= Vector3.Dot(hit.rigidbody.GetPointVelocity(hit.point), direction);
                    }
                    float gap = hit.distance * intoSurface / speed;
                    float required = BumperMath.RequiredDeceleration(closing, gap, tuning.BumperSkin, touchSpeed);
                    if (required <= 0f) continue;
                    // A corner can catch the blade and bow at once. Count each normal only to the extent still unmet.
                    float missing = Mathf.Min(required, tuning.BumperMaxDeceleration) - Vector3.Dot(demand, direction);
                    if (missing <= 0f) continue;
                    demand += direction * missing;
                    if (required > worst)
                    {
                        worst = required;
                        worstPoint = hit.point;
                    }
                }
                worst = demand.magnitude;
                if (worst > 0f)
                {
                    worstDirection = demand / worst;
                    worstClosing = Vector3.Dot(travel, worstDirection);
                }
            }

            for (int c = 0; c < count; c++)
            {
                Collider col = buffer[c];
                Rigidbody other = col.attachedRigidbody;
                if (other == null || other == body || other.isKinematic)
                {
                    continue;
                }
                Vector3 otherVelocity = other.linearVelocity;
                for (int i = 0; i < probes.Length; i++)
                {
                    Vector3 probe = origin + rotation * probes[i];
                    Vector3 closest = col.ClosestPoint(probe);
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
                        worstOther = other;
                        worstMass = other.mass;
                    }
                }
            }

            float brake = BumperMath.BrakeDeceleration(worst, worstClosing, tuning.BumperEngageDeceleration,
                tuning.BumperMaxDeceleration, engaged, dt, touchSpeed);
            if (brake > 0f && hull != null && dt > 0f)
            {
                // The hull, water and both blades share a single stopping budget. The previous step includes
                // joint thrust and blade impacts that the hull drag estimate alone cannot see.
                Vector3 coast = velocityAfterBrake.HasValue ? (velocity - velocityAfterBrake.Value) / dt
                    : hull.LastHull.Force / body.mass;
                float extra = Vector3.Dot(coast, worstDirection);
                brake = Mathf.Min(brake + Mathf.Min(extra, tuning.BumperMaxDeceleration), (worstClosing - touchSpeed) / dt);
                // A grazing blade can also brake along the surface, beyond the normal component above.
                if (speed > touchSpeed && worstOther == null)
                {
                    float remaining = tuning.BumperMaxDeceleration * speed + Vector3.Dot(coast, travel);
                    brake = Mathf.Min(brake, remaining / worstClosing);
                }
            }
            if (brake <= 0f)
            {
                velocityAfterBrake = count > 0 && speed > touchSpeed ? velocity : null;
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
            velocityAfterBrake = velocity - worstDirection * (LastDeceleration * dt);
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
