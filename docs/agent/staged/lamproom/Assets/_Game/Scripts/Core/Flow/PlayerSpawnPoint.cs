using UnityEngine;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Where the player stands in a content scene without a boat. Publishes itself in a <see cref="PlayerSpawnAnchor"/>
    /// while enabled; the rig places the head at <see cref="EyeHeight"/> above this point, facing <see cref="Facing"/>
    /// (yaw only), always behind a fade (07-comfort.md). This component never moves the rig itself.
    /// </summary>
    public sealed class PlayerSpawnPoint : MonoBehaviour
    {
        [SerializeField] private PlayerSpawnAnchor anchor;
        [Tooltip("Eye height above this point after the recenter (m). The game is played seated; this is the virtual " +
                 "eye height in the room (standing adult eye ≈ 1.6 m).")]
        [Min(0.3f)]
        [SerializeField] private float eyeHeight = 1.6f;
        [Tooltip("Optional: face this point (yaw only) instead of this transform's forward.")]
        [SerializeField] private Transform lookAt;

        /// <summary>The anchor this point registers in.</summary>
        public PlayerSpawnAnchor Anchor => anchor;

        /// <summary>Virtual eye height above the spawn point, m.</summary>
        public float EyeHeight => eyeHeight;

        /// <summary>Facing of the player: towards <c>lookAt</c> on the horizontal plane, else this transform's rotation.</summary>
        public Quaternion Facing
        {
            get
            {
                if (lookAt != null)
                {
                    Vector3 d = lookAt.position - transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > 1e-6f)
                    {
                        return Quaternion.LookRotation(d, Vector3.up);
                    }
                }
                return transform.rotation;
            }
        }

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
