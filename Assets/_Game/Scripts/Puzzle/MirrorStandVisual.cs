using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Shows the puzzle's free-turning mirror (<see cref="source"/>, normal = its forward) on the swivel-stand model:
    /// the yoke only turns about up, the head tilts in the yoke (<see cref="MirrorStandPose"/>). Visual only; the puzzle
    /// keeps reading <see cref="source"/>. No allocations per frame.
    /// </summary>
    public sealed class MirrorStandVisual : MonoBehaviour
    {
        [SerializeField] private Transform source;
        [SerializeField] private Transform yawPivot;
        [SerializeField] private Transform pitchPivot;
        [Tooltip("World normal of the mirror's front face when the stand model is at rest (set by the builder).")]
        [SerializeField] private Vector3 restNormal = Vector3.forward;

        private Quaternion yawRest;
        private Quaternion pitchRest;
        private Quaternion lastYaw = Quaternion.identity;

        private void Awake()
        {
            yawRest = yawPivot.rotation;
            pitchRest = pitchPivot.rotation;
        }

        private void LateUpdate()
        {
            MirrorStandPose.Solve(restNormal, source.forward, lastYaw, out Quaternion yaw, out Quaternion tilt);
            lastYaw = yaw;
            yawPivot.rotation = yaw * yawRest;
            pitchPivot.rotation = tilt * yaw * pitchRest;
        }
    }
}
