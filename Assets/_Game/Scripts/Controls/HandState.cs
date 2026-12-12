using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Snapshot of one controller for gameplay: world pose (sampled after the rig moved this frame), the same pose in
    /// the rig root's frame (the boat seat frame, yaw only — use it to drive anything relative to the boat), analog
    /// grip/trigger, the latched grip, the thumbstick and the primary face button.
    /// </summary>
    public struct HandState
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 RigLocalPosition;
        public Quaternion RigLocalRotation;
        public float Grip;
        public float Trigger;
        /// <summary>Primary face button held (A on the right controller, X on the left): talk to the radio.</summary>
        public bool PrimaryButton;
        public bool GripHeld;
        public bool Tracked;

        /// <summary>Thumbstick, each axis -1..1 (left stick walks on foot, 02-gameplay.md 4b).</summary>
        public Vector2 Stick;

        /// <summary>Primary face button held (A on the right controller, X on the left).</summary>
        public bool Primary;
    }
}
