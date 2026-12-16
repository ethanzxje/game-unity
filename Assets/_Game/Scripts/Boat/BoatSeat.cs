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
        [Tooltip("Bow tip at the waterline in the boat's local frame (stepping ashore measures from here, 02-gameplay.md 4b).")]
        [SerializeField] private Vector3 bowLocal = new Vector3(0f, 0f, 1.6f);

        [Tooltip("The player starts on foot at this seat's position, facing its +Z (the widened lamp room: the player stands and walks, " +
                 "02-gameplay.md §5). The shore controller reads it when the seat registers; boats leave it off.")]
        [SerializeField] private bool startOnFoot;

        [System.NonSerialized] private bool occupied = true;

        /// <summary>True when the scene starts with the player standing at this seat's position instead of sitting.</summary>
        public bool StartOnFoot => startOnFoot;

        /// <summary>The boat body transform (interpolated pose).</summary>
        public Transform Boat => boat;

        /// <summary>Seat position in the boat's local frame (x, z used; height comes from the water level).</summary>
        public Vector3 SeatLocalOffset => boat != null ? boat.InverseTransformPoint(transform.position) : Vector3.zero;

        /// <summary>World Y of the eye point at rest.</summary>
        public float RestEyeY => waterLevel + eyeHeightAboveWater;

        /// <summary>Seated eye height above water (m).</summary>
        public float EyeHeightAboveWater => eyeHeightAboveWater;

        /// <summary>World position of the bow tip.</summary>
        public Vector3 BowWorld => boat != null ? boat.TransformPoint(bowLocal) : transform.position;

        /// <summary>
        /// True while the player sits here (default). False while the player is ashore (02-gameplay.md 4b): the oars
        /// ignore the hands and rest. Set by the shore controller only.
        /// </summary>
        public bool Occupied
        {
            get => occupied;
            set => occupied = value;
        }

        private void OnEnable()
        {
            Occupied = true;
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
