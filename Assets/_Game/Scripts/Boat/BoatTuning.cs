using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Tuned values of the boat body (02-gameplay.md "Tuning table" records the current values and why). The class
    /// defaults are the tuned values; the builder rewrites the asset when <see cref="CurrentVersion"/> changes.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Tuning/Boat Tuning", fileName = "BoatTuning")]
    public sealed class BoatTuning : ScriptableObject
    {
        /// <summary>Bump when a default changes so the builder refreshes the asset.</summary>
        public const int CurrentVersion = 2;

        [SerializeField] private int version = CurrentVersion;

        [Header("Body (02-gameplay.md: hull 80 kg + player 75 kg)")]
        [SerializeField] private float mass = 155f;
        [Tooltip("Centre of mass in the hull frame (origin = design waterline, midship), m.")]
        [SerializeField] private Vector3 centerOfMass = new Vector3(0f, 0.05f, -0.38f);
        [Tooltip("Inertia about body x (pitch), y (yaw), z (roll), kg·m². Includes the water's added inertia.")]
        [SerializeField] private Vector3 inertia = new Vector3(50f, 60f, 10f);

        [Header("Water")]
        [SerializeField] private float waterDensity = 1000f;
        [SerializeField] private float gravity = 9.81f;
        [Tooltip("Linear drag per wetted area: x sway, y heave, z surge, N·s/m³.")]
        [SerializeField] private Vector3 dragLinear = new Vector3(35f, 500f, 15.3f);
        [Tooltip("Quadratic drag per wetted area: x, y, z, N·s²/m⁴.")]
        [SerializeField] private Vector3 dragQuadratic = new Vector3(0f, 0f, 0.4f);
        [Tooltip("Extra angular damping about x pitch, y yaw, z roll, N·m·s/rad.")]
        [SerializeField] private Vector3 angularLinear = new Vector3(300f, 0f, 300f);
        [Tooltip("Extra quadratic angular damping about x, y, z, N·m·s²/rad².")]
        [SerializeField] private Vector3 angularQuadratic = new Vector3(0f, 450f, 0f);
        [Tooltip("Wetted area at rest, m² (angular damping scales with wetted / this).")]
        [SerializeField] private float referenceWettedArea = 1.77f;

        [Header("Comfort safety net (07-comfort.md) — BoatLimits")]
        [SerializeField] private float maxSpeed = 2.5f;
        [SerializeField] private float maxYawRateDegrees = 30f;

        [Header("Soft contact (07-comfort.md: collision deceleration ≤ 3 m/s²)")]
        [Tooltip("The bumper starts braking when stopping before the obstacle needs this deceleration, m/s².")]
        [SerializeField] private float bumperEngageDeceleration = 2.2f;
        [Tooltip("Largest deceleration the bumper applies, m/s².")]
        [SerializeField] private float bumperMaxDeceleration = 2.8f;
        [Tooltip("Gap left between hull and obstacle when the bumper has stopped the boat, m.")]
        [SerializeField] private float bumperSkin = 0.05f;
        [Tooltip("Closing speed under which the bumper lets the contact itself finish the stop, m/s.")]
        [SerializeField] private float bumperMinClosingSpeed = 0.08f;

        public int Version => version;
        public float Mass => mass;
        public Vector3 CenterOfMass => centerOfMass;
        public Vector3 Inertia => inertia;
        public float Gravity => gravity;
        public float MaxSpeed => maxSpeed;
        public float MaxYawRateDegrees => maxYawRateDegrees;
        public float BumperEngageDeceleration => bumperEngageDeceleration;
        public float BumperMaxDeceleration => bumperMaxDeceleration;
        public float BumperSkin => bumperSkin;
        public float BumperMinClosingSpeed => bumperMinClosingSpeed;

        /// <summary>The hull coefficients as the plain struct <see cref="HullForces"/> takes.</summary>
        public HullDrag ToHullDrag()
        {
            return new HullDrag
            {
                Density = waterDensity,
                Gravity = gravity,
                Linear = dragLinear,
                Quadratic = dragQuadratic,
                AngularLinear = angularLinear,
                AngularQuadratic = angularQuadratic,
                ReferenceWettedArea = referenceWettedArea,
            };
        }
    }
}
