using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// Where a world-space panel goes when it opens (06-ui-ux.md "Placement and size"; skill vr-ui): in front of the
    /// head along its yaw only (never its pitch or roll), at a distance, a few degrees below eye level, turned to face
    /// the eye with a level horizon. Placed once; never head-locked.
    /// </summary>
    public static class PanelPlacement
    {
        /// <summary>
        /// Panel pose for a head pose. The returned rotation's forward points away from the eye (Unity UI faces -forward).
        /// </summary>
        public static void Place(Vector3 headPosition, Quaternion headRotation, float distance, float degreesBelow,
            out Vector3 position, out Quaternion rotation)
        {
            Vector3 forward = Flat(headRotation * Vector3.forward);
            if (forward.sqrMagnitude < 1e-6f)
            {
                // Looking straight up or down: the head's up (or down) vector points where the face points.
                forward = Flat(headRotation * Vector3.up);
                if (forward.sqrMagnitude < 1e-6f)
                {
                    forward = Vector3.forward;
                }
            }
            forward.Normalize();
            position = headPosition + forward * distance + Vector3.down * (distance * Mathf.Tan(degreesBelow * Mathf.Deg2Rad));
            rotation = Quaternion.LookRotation(position - headPosition, Vector3.up);
        }

        /// <summary>Position on a circle around the head at yaw <paramref name="yawDegrees"/> (guide cards).</summary>
        public static Vector3 AroundHead(Vector3 head, float yawDegrees, float distance, float degreesBelow)
        {
            float r = yawDegrees * Mathf.Deg2Rad;
            return head + new Vector3(Mathf.Sin(r) * distance, -distance * Mathf.Tan(degreesBelow * Mathf.Deg2Rad), Mathf.Cos(r) * distance);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
