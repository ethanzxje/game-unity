using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Pose math for held objects (plain, no scene access): where an object goes for a hand pose, per <see cref="GrabMode"/>,
    /// given the poses captured at the moment of the grab. Grabbable resolves contact and release from this target.
    /// </summary>
    public static class GrabFollow
    {
        /// <summary>Free: keep the object's pose relative to the hand from the grab.</summary>
        public static Pose Free(Pose hand, Pose objectInHand)
        {
            return new Pose(hand.position + hand.rotation * objectInHand.position, hand.rotation * objectInHand.rotation);
        }

        /// <summary>Swivel: rotate by the hand's rotation change since the grab, about the object's own pivot.</summary>
        public static Quaternion Swivel(Quaternion handAtGrab, Quaternion handNow, Quaternion objectAtGrab)
        {
            return handNow * Quaternion.Inverse(handAtGrab) * objectAtGrab;
        }

        /// <summary>Yaw: the object turns by the change of the hand's bearing around the vertical through the pivot.</summary>
        public static float YawDelta(Vector3 pivot, Vector3 handAtGrab, Vector3 handNow)
        {
            float a = Mathf.Atan2(handAtGrab.x - pivot.x, handAtGrab.z - pivot.z) * Mathf.Rad2Deg;
            float b = Mathf.Atan2(handNow.x - pivot.x, handNow.z - pivot.z) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(a, b);
        }

        /// <summary>Slide: hand travel along the world axis added to the offset at the grab, clamped to 0..travel.</summary>
        public static float Slide(Vector3 axis, Vector3 handAtGrab, Vector3 handNow, float offsetAtGrab, float travel)
        {
            return Mathf.Clamp(offsetAtGrab + Vector3.Dot(handNow - handAtGrab, axis.normalized), 0f, travel);
        }

        /// <summary>Twist: the hand's rotation since the grab about <paramref name="axis"/>, degrees (−180..180).</summary>
        public static float Twist(Quaternion handAtGrab, Quaternion handNow, Vector3 axis)
        {
            Quaternion delta = handNow * Quaternion.Inverse(handAtGrab);
            Vector3 a = axis.normalized;
            Vector3 v = new Vector3(delta.x, delta.y, delta.z);
            Vector3 p = Vector3.Dot(v, a) * a;
            var twist = new Quaternion(p.x, p.y, p.z, delta.w);
            float mag = Mathf.Sqrt(twist.x * twist.x + twist.y * twist.y + twist.z * twist.z + twist.w * twist.w);
            if (mag < 1e-6f)
            {
                return 0f;
            }
            twist.x /= mag;
            twist.y /= mag;
            twist.z /= mag;
            twist.w /= mag;
            twist.ToAngleAxis(out float angle, out Vector3 twistAxis);
            if (angle > 180f)
            {
                angle -= 360f;
            }
            return Vector3.Dot(twistAxis, a) >= 0f ? angle : -angle;
        }
    }
}
