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
        public const int CurrentVersion = 7;

        [SerializeField] private int version = CurrentVersion;

        [Header("Body (02-gameplay.md: hull 80 kg + player 75 kg)")]
        [SerializeField] private float mass = 155f;
        [Tooltip("Centre of mass in the hull frame (origin = waterline at rest, the model's origin fore and aft), m. z = over the centre of buoyancy of the RowBoatEdit1 proxy: level trim.")]
        [SerializeField] private Vector3 centerOfMass = new Vector3(0f, 0.05f, -0.38f);
        [Tooltip("Inertia about body x (pitch), y (yaw), z (roll), kg·m². Includes the water's added inertia.")]
        [SerializeField] private Vector3 inertia = new Vector3(50f, 40f, 10f);

        [Header("Water")]
        [SerializeField] private float waterDensity = 1000f;
        [SerializeField] private float gravity = 9.81f;
        [Tooltip("Linear drag per wetted area: x sway, y heave, z surge, N·s/m³. RowBoatEdit1 wets 2.685 m² at rest (the hull before it: 2.523 m²): every value × 0.94 keeps the hull's total drag.")]
        [SerializeField] private Vector3 dragLinear = new Vector3(32.9f, 470f, 14.4f);
        [Tooltip("Quadratic drag per wetted area: x, y, z, N·s²/m⁴.")]
        [SerializeField] private Vector3 dragQuadratic = new Vector3(0f, 0f, 0.376f);
        [Tooltip("Extra angular damping about x pitch, y yaw, z roll, N·m·s/rad.")]
        [SerializeField] private Vector3 angularLinear = new Vector3(375f, 320f, 375f);
        [Tooltip("Extra quadratic angular damping about x, y, z, N·m·s²/rad².")]
        [SerializeField] private Vector3 angularQuadratic = new Vector3(0f, 0f, 0f);
        [Tooltip("Wetted area at rest, m² (angular damping scales with wetted / this).")]
        [SerializeField] private float referenceWettedArea = 1.77f;

        [Header("Comfort safety net (07-comfort.md) — BoatLimits")]
        [SerializeField] private float maxSpeed = 2.5f;
        [SerializeField] private float maxYawRateDegrees = 30f;

        [Header("Soft contact (07-comfort.md: collision deceleration ≤ 3 m/s²)")]
        [Tooltip("The bumper starts braking when stopping before the obstacle needs this deceleration, m/s².")]
        [SerializeField] private float bumperEngageDeceleration = 1.8f;
        [Tooltip("Target ceiling for combined braking, water resistance and oar forces, m/s².")]
        [SerializeField] private float bumperMaxDeceleration = 2.25f;
        [Tooltip("Gap left between hull and obstacle when the bumper has stopped the boat, m.")]
        [SerializeField] private float bumperSkin = 0.05f;
        [Tooltip("Deceleration the contact itself may cause when it finishes the stop in one physics step, m/s²: the bumper brakes down to this × fixed step (0.028 m/s at 72 Hz) and leaves the rest to the contact.")]
        [SerializeField] private float bumperTouchDeceleration = 2f;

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
        public float BumperTouchDeceleration => bumperTouchDeceleration;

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
