using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// A floating box prop (crate): the same <see cref="HullForces"/> as the boat on a 12-triangle box, so props ride
    /// the same water and current the boat feels. Budget: ≤ 10 props inside the physics budget (09-performance.md).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FloatingProp : MonoBehaviour
    {
        [SerializeField] private WaterAnchor waterAnchor;
        [SerializeField] private Vector3 size = new Vector3(0.5f, 0.5f, 0.5f);
        [SerializeField] private float mass = 12f;
        [Tooltip("Linear drag per wetted area along x, y, z, N·s/m³.")]
        [SerializeField] private Vector3 dragLinear = new Vector3(60f, 400f, 60f);
        [Tooltip("Angular damping about x, y, z, N·m·s/rad.")]
        [SerializeField] private Vector3 angularLinear = new Vector3(3f, 3f, 3f);

        private Rigidbody body;
        private HullForces hull;
        private HullDrag drag;
        private WaterQuery waterOverride;
        [System.NonSerialized] private bool initialized;

        /// <summary>See <see cref="BoatBody.ManualStepping"/>.</summary>
        public bool ManualStepping { get; set; }

        public Rigidbody Body => body;

        public WaterQuery Water
        {
            get => waterOverride != null ? waterOverride : (waterAnchor != null ? waterAnchor.Query : null);
            set => waterOverride = value;
        }

        public void Initialize()
        {
            if (initialized)
            {
                return;
            }
            body = GetComponent<Rigidbody>();
            body.mass = mass;
            body.useGravity = false;
            hull = new HullForces(HullMesh.Box(size));
            drag = new HullDrag
            {
                Density = 1000f,
                Gravity = 9.81f,
                Linear = dragLinear,
                AngularLinear = angularLinear,
                ReferenceWettedArea = size.x * size.z + 2f * (size.x + size.z) * (mass / (1000f * size.x * size.z)),
            };
            initialized = true;
        }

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
            WaterQuery water = Water;
            if (water == null)
            {
                return;
            }
            hull.Compute(body.position, body.rotation, body.worldCenterOfMass, body.linearVelocity,
                body.angularVelocity, water, waterTime, drag, out HullResult result);
            body.AddForce(result.Force + new Vector3(0f, -drag.Gravity * body.mass, 0f));
            body.AddTorque(result.Torque);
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
