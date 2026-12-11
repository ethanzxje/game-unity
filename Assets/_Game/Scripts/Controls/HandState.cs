using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Snapshot of one controller for gameplay: world pose (sampled after the rig moved this frame), the same pose in
    /// the rig root's frame (the boat seat frame, yaw only — use it to drive anything relative to the boat), analog
    /// grip/trigger and the latched grip.
    /// </summary>
    public struct HandState
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 RigLocalPosition;
        public Quaternion RigLocalRotation;
        public float Grip;
        public float Trigger;
        public bool GripHeld;
        public bool Tracked;
    }
}
