using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Tuned values of the paddle, its blade and the two hand joints (02-gameplay.md "Tuning table"). The class
    /// defaults are the tuned values; the builder rewrites the asset when <see cref="CurrentVersion"/> changes.
    /// Paddle frame: origin at the blade tip, +Y along the shaft to the top grip, +Z the blade normal.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Tuning/Paddle Tuning", fileName = "PaddleTuning")]
    public sealed class PaddleTuning : ScriptableObject
    {
        /// <summary>Bump when a default changes so the builder refreshes the asset.</summary>
        public const int CurrentVersion = 1;

        [SerializeField] private int version = CurrentVersion;

        [Header("Body (02-gameplay.md: paddle 1.45 m, blade 0.08 m²)")]
        [SerializeField] private float length = 1.45f;
        [SerializeField] private float bladeLength = 0.45f;
        [SerializeField] private float bladeWidth = 0.18f;
        [SerializeField] private float mass = 0.5f;
        [SerializeField] private float centerOfMassY = 0.62f;
        [Tooltip("Inertia about paddle x, y (shaft axis), z, kg·m². The shaft-axis value is raised for a stable roll drive.")]
        [SerializeField] private Vector3 inertia = new Vector3(0.09f, 0.02f, 0.09f);
        [Tooltip("Lowest point of the shaft a hand can hold, m from the blade tip.")]
        [SerializeField] private float gripMinY = 0.5f;

        [Header("Blade (BladeForces)")]
        [SerializeField] private float waterDensity = 1000f;
        [Tooltip("Normal-force coefficient (effective, includes unsteady flow).")]
        [SerializeField] private float normalCoefficient = 1.85f;
        [SerializeField] private float tangentCoefficient = 0.02f;
        [Tooltip("Total blade force at which the blade ventilates, N (cap of the normal force, fully submerged).")]
        [SerializeField] private float bladeForceCap = 115f;
        [Tooltip("Solve the blade force as implicit PhysX drives (stable for a light paddle at 1/72 s) instead of explicit forces.")]
        [SerializeField] private bool implicitBladeDrive = true;

        [Header("Hand joints (PaddleGrip) — 07-comfort.md: ghost 30 mm, release 300 mm")]
        [SerializeField] private float handSpring = 20000f;
        [SerializeField] private float handDamper = 100f;
        [SerializeField] private float handMaxForce = 1500f;
        [Tooltip("Natural frequency (rad/s) and damping ratio of the drive that turns the paddle about its shaft to the hands.")]
        [SerializeField] private float rollFrequency = 100f;
        [Tooltip("Largest torque the hands put on the shaft to hold the blade angle, N·m.")]
        [SerializeField] private float rollMaxTorque = 15f;
        [SerializeField] private float rollDampingRatio = 1f;
        [SerializeField] private float ghostSeparation = 0.03f;
        [SerializeField] private float releaseSeparation = 0.3f;
        [Tooltip("A hand grabs the shaft within this distance, m.")]
        [SerializeField] private float grabRadius = 0.12f;
        [SerializeField] private int solverIterations = 12;
        [SerializeField] private int solverVelocityIterations = 4;

        public int Version => version;
        public float Length => length;
        public float BladeLength => bladeLength;
        public float BladeWidth => bladeWidth;
        public float BladeArea => bladeLength * bladeWidth;
        public float Mass => mass;
        public float CenterOfMassY => centerOfMassY;
        public Vector3 Inertia => inertia;
        public float GripMinY => gripMinY;
        public bool ImplicitBladeDrive => implicitBladeDrive;
        public float HandSpring => handSpring;
        public float HandDamper => handDamper;
        public float HandMaxForce => handMaxForce;
        public float RollFrequency => rollFrequency;
        public float RollMaxTorque => rollMaxTorque;
        public float RollDampingRatio => rollDampingRatio;
        public float GhostSeparation => ghostSeparation;
        public float ReleaseSeparation => releaseSeparation;
        public float GrabRadius => grabRadius;
        public int SolverIterations => solverIterations;
        public int SolverVelocityIterations => solverVelocityIterations;

        /// <summary>Blade coefficients for one of <paramref name="samples"/> equal sample points.</summary>
        public BladeParams ToBladeParams(int samples)
        {
            return new BladeParams
            {
                Density = waterDensity,
                NormalCoefficient = normalCoefficient,
                TangentCoefficient = tangentCoefficient,
                SampleArea = BladeArea / samples,
                PressureCap = BladeArea > 0f ? bladeForceCap / BladeArea : 0f,
            };
        }
    }
}
