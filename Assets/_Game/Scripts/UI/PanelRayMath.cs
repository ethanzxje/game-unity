using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// Plain math for the controller ray on a flat world-space panel (06-ui-ux.md "Ray"): ray–plane hit from the
    /// front side, hit test against element rectangles in panel units, slider value from the hit point.
    /// </summary>
    public static class PanelRayMath
    {
        /// <summary>
        /// Distance along the ray to the panel plane. The panel's <paramref name="panelForward"/> points away from the
        /// viewer (Unity UI faces -forward); only rays entering from the front within <paramref name="maxDistance"/> hit.
        /// </summary>
        public static bool Hit(Vector3 origin, Vector3 direction, Vector3 panelPoint, Vector3 panelForward,
            float maxDistance, out float distance)
        {
            distance = 0f;
            float d = Vector3.Dot(direction, panelForward);
            if (d <= 1e-5f)
            {
                return false;
            }
            distance = Vector3.Dot(panelPoint - origin, panelForward) / d;
            return distance > 0f && distance <= maxDistance;
        }

        /// <summary>
        /// Index of the rectangle containing <paramref name="point"/>, the last one in the list winning (drawn on top);
        /// -1 when none. Rectangles with <paramref name="active"/>[i] false are skipped.
        /// </summary>
        public static int HitIndex(Vector2 point, Rect[] rects, bool[] active, int count)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                if (active[i] && rects[i].Contains(point))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Slider value 0..1 for a hit at <paramref name="x"/> along a track from xMin to xMax.</summary>
        public static float SliderValue(float x, float xMin, float xMax)
        {
            if (xMax - xMin <= 1e-5f)
            {
                return 0f;
            }
            return Mathf.Clamp01((x - xMin) / (xMax - xMin));
        }
    }
}
