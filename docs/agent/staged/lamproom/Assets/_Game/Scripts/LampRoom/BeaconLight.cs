using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.LampRoom
{
    /// <summary>
    /// Thin bridge on the beacon's light (child of <c>Beacon</c>, so it turns with the lens): steps
    /// <see cref="BeaconRamp"/> on <c>beaconLit</c> and sets the intensity; the light is disabled while dark so it
    /// costs nothing. Ramp ≥ 2 s (03-content.md).
    /// </summary>
    [RequireComponent(typeof(Light))]
    [DisallowMultipleComponent]
    public sealed class BeaconLight : MonoBehaviour
    {
        [Tooltip("Optional: true = ramp up, false = ramp down.")]
        [SerializeField] private BoolEventChannel beaconLit;
        [Tooltip("Seconds from dark to full (03-content.md: ≥ 2 s).")]
        [Min(BeaconRamp.MinRampSeconds)]
        [SerializeField] private float rampSeconds = BeaconRamp.MinRampSeconds;
        [Tooltip("Light intensity at full level.")]
        [Min(0f)]
        [SerializeField] private float litIntensity = 2f;
        [Tooltip("Lit from the first frame (no ramp) when the scene opens.")]
        [SerializeField] private bool startLit = true;

        private Light beacon;
        private BeaconRamp ramp;

        /// <summary>The ramp state (test seam).</summary>
        public BeaconRamp Ramp => ramp;

        /// <summary>Ramp up (true) or down (false).</summary>
        public void SetLit(bool lit)
        {
            ramp.SetLit(lit);
        }

        private void Awake()
        {
            beacon = GetComponent<Light>();
            ramp = new BeaconRamp(rampSeconds, startLit);
            Apply();
        }

        private void OnEnable()
        {
            if (beaconLit != null)
            {
                beaconLit.Raised += SetLit;
            }
        }

        private void OnDisable()
        {
            if (beaconLit != null)
            {
                beaconLit.Raised -= SetLit;
            }
        }

        private void Update()
        {
            if (ramp.IsSettled)
            {
                return;
            }
            ramp.Step(Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            beacon.intensity = litIntensity * ramp.Level;
            beacon.enabled = ramp.Level > 0f;
        }
    }
}
