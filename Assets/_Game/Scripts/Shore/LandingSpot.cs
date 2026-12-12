using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// A place where the player can step from the boat onto land (02-gameplay.md 4b): the dock footprint the bow must
    /// reach (a box in this transform's frame) and the stand point (feet position, facing its +Z) the player lands on.
    /// Registers in a <see cref="LandingSpotSet"/> while enabled.
    /// </summary>
    public sealed class LandingSpot : MonoBehaviour
    {
        [SerializeField] private LandingSpotSet set;
        [Tooltip("Dock footprint centre in this transform's frame (m).")]
        [SerializeField] private Vector3 dockCenter;
        [Tooltip("Dock footprint size in this transform's frame (m); height is ignored.")]
        [SerializeField] private Vector3 dockSize = new Vector3(2f, 1f, 2f);
        [Tooltip("Where the feet land (on the deck), facing its +Z.")]
        [SerializeField] private Transform standPoint;

        /// <summary>Horizontal distance from <paramref name="bowWorld"/> to the dock footprint (0 over it).</summary>
        public float BowDistance(Vector3 bowWorld)
        {
            Transform t = transform;
            return ShoreRules.HorizontalDistanceToBox(bowWorld, t.TransformPoint(dockCenter), t.rotation, dockSize * 0.5f);
        }

        /// <summary>Feet position on landing.</summary>
        public Vector3 StandPosition => standPoint != null ? standPoint.position : transform.position;

        /// <summary>Facing yaw on landing (degrees).</summary>
        public float StandYaw => (standPoint != null ? standPoint : transform).eulerAngles.y;

        private void OnEnable()
        {
            if (set != null)
            {
                set.Add(this);
            }
        }

        private void OnDisable()
        {
            if (set != null)
            {
                set.Remove(this);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireCube(dockCenter, dockSize);
        }
    }
}
