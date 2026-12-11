using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// The player's seat on a boat: publishes itself in a <see cref="BoatSeatAnchor"/> so the rig in the persistent
    /// scene can follow it. The seat transform is a child of the boat body (interpolated rigidbody); the eye point is
    /// <see cref="EyeHeightAboveWater"/> above the water level at rest (07-comfort.md: 0.9 m).
    /// </summary>
    public sealed class BoatSeat : MonoBehaviour
    {
        [SerializeField] private BoatSeatAnchor anchor;
        [Tooltip("The boat body whose position and yaw the rig follows (root of the boat).")]
        [SerializeField] private Transform boat;
        [Tooltip("Water surface height at rest (m, world Y). Constant in Foundation; WaterLevel drives it later.")]
        [SerializeField] private float waterLevel;
        [Tooltip("Seated eye height above the water (07-comfort.md).")]
        [SerializeField] private float eyeHeightAboveWater = 0.9f;

        /// <summary>The boat body transform (interpolated pose).</summary>
        public Transform Boat => boat;

        /// <summary>Seat position in the boat's local frame (x, z used; height comes from the water level).</summary>
        public Vector3 SeatLocalOffset => boat != null ? boat.InverseTransformPoint(transform.position) : Vector3.zero;

        /// <summary>World Y of the eye point at rest.</summary>
        public float RestEyeY => waterLevel + eyeHeightAboveWater;

        /// <summary>Seated eye height above water (m).</summary>
        public float EyeHeightAboveWater => eyeHeightAboveWater;

        private void OnEnable()
        {
            if (anchor != null)
            {
                anchor.Set(this);
            }
        }

        private void OnDisable()
        {
            if (anchor != null)
            {
                anchor.Clear(this);
            }
        }
    }
}
