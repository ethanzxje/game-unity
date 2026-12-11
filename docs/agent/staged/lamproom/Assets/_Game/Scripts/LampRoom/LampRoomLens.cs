using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.LampRoom
{
    /// <summary>
    /// Thin bridge on <c>Lens_Pivot</c>: steps <see cref="LensRotation"/> and writes the lens rotation (about the
    /// parent's up axis) and the crank rotation (about the horizontal line from the lens axis to the crank, the
    /// crank's rest pose kept). Starts / stops on <c>beaconLit</c> (true = spin). The camera rig is never touched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LampRoomLens : MonoBehaviour
    {
        [Tooltip("Full lens speed, °/s (03-content.md: ≤ 10 °/s; a real lens turns once every 30–60 s).")]
        [Range(0f, LensRotation.MaxDegreesPerSecond)]
        [SerializeField] private float degreesPerSecond = LensRotation.DefaultDegreesPerSecond;
        [Tooltip("Seconds from standstill to full speed and back (0 = instant).")]
        [Min(0f)]
        [SerializeField] private float easeSeconds = 2f;
        [Tooltip("Brass crank (Crank_Pivot); optional.")]
        [SerializeField] private Transform crank;
        [Tooltip("Crank angle per lens angle.")]
        [Min(0f)]
        [SerializeField] private float crankRatio = LensRotation.DefaultCrankRatio;
        [Tooltip("Spin from the first frame (no ease) when the scene opens.")]
        [SerializeField] private bool spinOnStart = true;
        [Tooltip("Optional: true = spin up, false = slow to a stop (the beacon relighting, Story phase).")]
        [SerializeField] private BoolEventChannel beaconLit;

        private LensRotation rotation;
        private Quaternion lensRest;
        private Quaternion crankRest;
        private Vector3 crankAxis;

        /// <summary>The lens state (test seam).</summary>
        public LensRotation Rotation => rotation;

        /// <summary>Start (true) or stop (false) the lens, eased.</summary>
        public void SetSpinning(bool on)
        {
            rotation.SetSpinning(on);
        }

        private void Awake()
        {
            lensRest = transform.localRotation;
            rotation = new LensRotation(degreesPerSecond, easeSeconds, crankRatio, spinOnStart);
            if (crank != null)
            {
                crankRest = crank.localRotation;
                // Horizontal line from the lens axis to the crank, in the crank parent's frame (fixed: the crank is
                // not a child of the lens).
                Vector3 radial = crank.position - transform.position;
                radial.y = 0f;
                Vector3 world = radial.sqrMagnitude > 1e-6f ? radial.normalized : crank.right;
                crankAxis = crank.parent != null ? crank.parent.InverseTransformDirection(world) : world;
            }
        }

        private void OnEnable()
        {
            if (beaconLit != null)
            {
                beaconLit.Raised += SetSpinning;
            }
        }

        private void OnDisable()
        {
            if (beaconLit != null)
            {
                beaconLit.Raised -= SetSpinning;
            }
        }

        private void Update()
        {
            if (!rotation.IsActive)
            {
                return;
            }
            rotation.Step(Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            transform.localRotation = Quaternion.AngleAxis(rotation.Angle, Vector3.up) * lensRest;
            if (crank != null)
            {
                crank.localRotation = Quaternion.AngleAxis(rotation.CrankAngle, crankAxis) * crankRest;
            }
        }
    }
}
