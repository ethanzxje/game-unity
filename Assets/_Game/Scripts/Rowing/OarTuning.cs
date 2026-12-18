using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Tuned values of the two oars, their blades, the oarlock joints and the hand drives (02-gameplay.md "Tuning
    /// table"). The class defaults are the tuned values; the builder rewrites the asset from them.
    /// Geometry is given for the starboard oar and mirrored for the port oar.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Tuning/Oar Tuning", fileName = "OarTuning")]
    public sealed class OarTuning : ScriptableObject
    {
        /// <summary>Bump when a default changes so the builder refreshes the asset.</summary>
        public const int CurrentVersion = 8;

        [SerializeField] private int version = CurrentVersion;

        [Header("Geometry (02-gameplay.md Numbers: RowBoatEdit1 oarlocks, 2.2 m oars)")]
        [Tooltip("Starboard oarlock pin in the boat frame (origin = waterline at rest), m: the model's RB2_Oar_R pivot (0.665, 0.486, 0.034) lifted 0.081 m with the model. Port = mirrored in X.")]
        [SerializeField] private Vector3 pin = new Vector3(0.665f, 0.567f, 0.034f);
        [Tooltip("Pin → grip point of the hand on the handle, m.")]
        [SerializeField] private float inboard = 0.40f;
        [Tooltip("Pin → blade tip, m (oar length 2.2 m = outboard + inboard + the handle end beyond the hand).")]
        [SerializeField] private float outboard = 1.73f;
        [SerializeField] private float bladeLength = 0.45f;
        [SerializeField] private float bladeWidth = 0.155f;
        [Tooltip("Sweep limit either side of athwartships, degrees.")]
        [SerializeField] private float sweepLimitDegrees = 60f;
        [Tooltip("Lift limits, degrees: blade deepest (negative) and blade highest. -36: the pins are 0.567 m above the water, so the hard stroke's 0.25 m blade depth needs -32.9 deg.")]
        [SerializeField] private float liftMinDegrees = -36f;
        [SerializeField] private float liftMaxDegrees = 12f;

        [Header("Body")]
        [SerializeField] private float mass = 2f;
        [Tooltip("Centre of mass along the shaft from the pin, m (negative = outboard).")]
        [SerializeField] private float centerOfMassY = -0.3f;
        [Tooltip("Inertia about the oar's x, y (shaft), z, kg·m², at the centre of mass.")]
        [SerializeField] private Vector3 inertia = new Vector3(0.8f, 0.05f, 0.8f);

        [Header("Blade (BladeForces)")]
        [SerializeField] private float waterDensity = 1000f;
        [Tooltip("Normal-force coefficient (effective, includes unsteady flow).")]
        [SerializeField] private float normalCoefficient = 1.25f;
        [SerializeField] private float tangentCoefficient = 0.02f;
        [Tooltip("Blade force at which the blade ventilates, N (cap of the normal force, fully submerged).")]
        [SerializeField] private float bladeForceCap = 115f;
        [Tooltip("Seconds for blade force to rise after each catch, in both rowing styles.")]
        [SerializeField] private float assistEntryRamp = 0.1f;
        [Tooltip("Solve the blade force as implicit PhysX drives (stable for a light oar at 1/72 s) instead of explicit forces.")]
        [SerializeField] private bool implicitBladeDrive = true;

        [Header("Hand drive (OarRig) — 07-comfort.md: ghost hand at 30 mm")]
        [SerializeField] private float handSpring = 30000f;
        [SerializeField] private float handDamper = 400f;
        [Tooltip("Largest force a hand puts on its handle, N.")]
        [SerializeField] private float handMaxForce = 600f;
        [Tooltip("Fastest the handle target follows a hand that jumped (tracking back, far off the sphere), m/s.")]
        [SerializeField] private float maxHandleSpeed = 2f;
        [Tooltip("The hand drive stops this far inside the joint limits, degrees.")]
        [SerializeField] private float limitMarginDegrees = 1f;
        [Tooltip("Ghost hand appears when the tracked hand is this far from the handle, m (07-comfort.md: 30 mm).")]
        [SerializeField] private float ghostSeparation = 0.03f;
        [Tooltip("Where an oar rests while its hand is not tracked (pause, controller off): sweep and lift, degrees.")]
        [SerializeField] private float restSweepDegrees = 0f;
        [SerializeField] private float restLiftDegrees = -8f;

        [Header("Forward strokes")]
        [Tooltip("Water grip for a two-oar forward stroke in Realistic, fading out by the top of the cruise band.")]
        [SerializeField] private float realisticWaterGrip = 0.8f;

        [Header("Easy rowing (RowingStyle.Easy, OarAssist)")]
        [Tooltip("Handle speed toward the bow above which the blade drops in, m/s.")]
        [SerializeField] private float assistDipSpeed = 0.05f;
        [Tooltip("Handle speed toward the bow under which the blade lifts out again, m/s (lower than the dip speed).")]
        [SerializeField] private float assistLiftSpeed = 0.015f;
        [Tooltip("Depth of the blade centre while it is in, m.")]
        [SerializeField] private float assistDepth = 0.15f;
        [Tooltip("Height of the blade tip above the water while it is out, m.")]
        [SerializeField] private float assistClearance = 0.15f;
        [Tooltip("Smoothing time of the measured hand speed, s.")]
        [SerializeField] private float assistSmoothing = 0.05f;
        [Tooltip("Yaw damping of the hull while both oars push together, N·m·s/rad (holds the course).")]
        [SerializeField] private float straightAssistDamping = 1500f;
        [Tooltip("How unequal the two hands may push (0..1 of the faster one) with the course still held.")]
        [SerializeField] private float straightAssistTolerance = 0.5f;
        [Tooltip("Share of the course hold that stays on while both blades are out (gliding between pushes), 0..1.")]
        [SerializeField] private float straightAssistGlide = 0.5f;
        [Tooltip("Share of the boat's own speed the blades do not feel, 0..1: a relaxed push still bites at cruise speed (0 = real water).")]
        [SerializeField] private float assistWaterGrip = 0.98f;
        [Tooltip("Forward speed at which the water grip is gone (m/s) and the band under it over which it fades (m/s): full-length easy strokes stay under the 2.5 m/s comfort cap by the water alone (07-comfort.md).")]
        [SerializeField] private float assistTopSpeed = 2.4f;
        [SerializeField] private float assistTopSpeedFade = 0.5f;
        [Tooltip("Blade normal-force coefficient multiplier in easy rowing.")]
        [SerializeField] private float assistBladeScale = 0.72f;
        [Tooltip("Multiplier on the hull's forward water drag in easy rowing (1 = real hull): the boat glides further between pushes.")]
        [SerializeField] private float assistGlideDrag = 0.65f;
        [Tooltip("Easy rowing, backing up (trigger held): water grip of the pull 0..1, and the speed astern (m/s) at which the pull stops adding speed.")]
        [SerializeField] private float assistReverseGrip = 0.85f;
        [SerializeField] private float assistReverseSpeed = 1.0f;
        [Tooltip("Easy rowing, brake (button held while the boat moves ahead): blade coefficient multiplier. The blade's force cap still holds.")]
        [SerializeField] private float assistBrakeScale = 6.4f;

        [Header("Solver")]
        [SerializeField] private int solverIterations = 32;
        [SerializeField] private int solverVelocityIterations = 4;

        public int Version => version;
        public float Mass => mass;
        public float CenterOfMassY => centerOfMassY;
        public Vector3 Inertia => inertia;
        public bool ImplicitBladeDrive => implicitBladeDrive;
        public float HandSpring => handSpring;
        public float HandDamper => handDamper;
        public float HandMaxForce => handMaxForce;
        public float MaxHandleSpeed => maxHandleSpeed;
        public float LimitMargin => limitMarginDegrees * Mathf.Deg2Rad;
        public float GhostSeparation => ghostSeparation;
        public float RestSweep => restSweepDegrees * Mathf.Deg2Rad;
        public float RestLift => restLiftDegrees * Mathf.Deg2Rad;
        public float SweepLimitDegrees => sweepLimitDegrees;
        public float LiftMinDegrees => liftMinDegrees;
        public float LiftMaxDegrees => liftMaxDegrees;
        public float BladeLength => bladeLength;
        public float BladeWidth => bladeWidth;
        public float BladeArea => bladeLength * bladeWidth;
        public float Outboard => outboard;
        public float Inboard => inboard;

        /// <summary>Pin → end of the handle, m: the hand grips <see cref="HandleEndBeyondGrip"/> short of it.</summary>
        public float HandleEnd => inboard + HandleEndBeyondGrip;

        /// <summary>Length of handle left beyond the middle of the hand, m.</summary>
        public const float HandleEndBeyondGrip = 0.07f;
        public float StraightAssistDamping => straightAssistDamping;
        public float RealisticWaterGrip => Mathf.Clamp01(realisticWaterGrip);
        public float AssistWaterGrip => Mathf.Clamp01(assistWaterGrip);
        public float AssistTopSpeed => Mathf.Max(0.1f, assistTopSpeed);
        public float AssistTopSpeedFade => Mathf.Max(1e-3f, assistTopSpeedFade);
        public float AssistBladeScale => assistBladeScale;
        public float AssistEntryRamp => Mathf.Max(0f, assistEntryRamp);
        public float AssistReverseGrip => Mathf.Clamp01(assistReverseGrip);
        public float AssistReverseSpeed => Mathf.Max(0.1f, assistReverseSpeed);
        public float AssistBrakeScale => Mathf.Max(1f, assistBrakeScale);
        public float AssistGlideDrag => Mathf.Clamp(assistGlideDrag, 0.1f, 1f);

        /// <summary>The easy-rowing values as the plain struct <see cref="OarAssist"/> takes.</summary>
        public OarAssistParams ToAssistParams()
        {
            return new OarAssistParams
            {
                DipRate = assistDipSpeed / Mathf.Max(0.05f, inboard),
                LiftRate = assistLiftSpeed / Mathf.Max(0.05f, inboard),
                Depth = assistDepth,
                Clearance = assistClearance,
                Smoothing = assistSmoothing,
                StraightTolerance = straightAssistTolerance,
                GlideShare = Mathf.Clamp01(straightAssistGlide),
            };
        }

        public int SolverIterations => solverIterations;
        public int SolverVelocityIterations => solverVelocityIterations;

        /// <summary>The oar on <paramref name="side"/> (+1 starboard, −1 port) as plain geometry.</summary>
        public OarGeometry Geometry(float side)
        {
            return new OarGeometry
            {
                Pin = new Vector3(side * Mathf.Abs(pin.x), pin.y, pin.z),
                Side = side,
                Inboard = inboard,
                Outboard = outboard,
                BladeLength = bladeLength,
                BladeWidth = bladeWidth,
                SweepMin = -sweepLimitDegrees * Mathf.Deg2Rad,
                SweepMax = sweepLimitDegrees * Mathf.Deg2Rad,
                LiftMin = liftMinDegrees * Mathf.Deg2Rad,
                LiftMax = liftMaxDegrees * Mathf.Deg2Rad,
            };
        }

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
