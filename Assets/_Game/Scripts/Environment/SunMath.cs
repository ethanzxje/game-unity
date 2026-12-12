using UnityEngine;

namespace MyVrGame.Environment
{
    /// <summary>
    /// Sun position conventions (plain math). Azimuth = compass direction of the sun in degrees (0 = +Z, 90 = +X),
    /// elevation = degrees above the horizon. A directional light shines away from the sun, so its rotation is
    /// pitch = elevation, yaw = azimuth + 180.
    /// </summary>
    public static class SunMath
    {
        /// <summary>Unit vector from the viewer toward the sun.</summary>
        public static Vector3 TowardSun(float elevationDeg, float azimuthDeg)
        {
            float e = elevationDeg * Mathf.Deg2Rad;
            float a = azimuthDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(e);
            return new Vector3(Mathf.Sin(a) * c, Mathf.Sin(e), Mathf.Cos(a) * c);
        }

        /// <summary>Rotation of the directional light for a sun at this elevation and azimuth.</summary>
        public static Quaternion LightRotation(float elevationDeg, float azimuthDeg)
        {
            return Quaternion.Euler(elevationDeg, Mathf.Repeat(azimuthDeg + 180f, 360f), 0f);
        }

        /// <summary>
        /// Cosines of the clearing the sky shader paints over an HDRI's own sun / moon: x = inner (fully filled),
        /// y = outer (untouched), the soft edge reaching 1.6 x the radius (capped at 89 degrees). Off = (3, 2): no
        /// direction has a cosine that high, so the shader's smoothstep stays 0.
        /// </summary>
        public static Vector2 HoleCosines(bool hide, float radiusDeg)
        {
            if (!hide)
            {
                return new Vector2(3f, 2f);
            }
            return new Vector2(Mathf.Cos(radiusDeg * Mathf.Deg2Rad), Mathf.Cos(Mathf.Min(89f, radiusDeg * 1.6f) * Mathf.Deg2Rad));
        }

        /// <summary>
        /// Cosines of the sun disk edge for the sky shader: x = inner (full brightness), y = outer (zero). The soft
        /// edge is 30 % of the radius on each side so the disk does not alias in the headset.
        /// </summary>
        public static Vector2 DiskCosines(float diameterDeg)
        {
            float r = Mathf.Max(diameterDeg, 0.01f) * 0.5f * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r * 0.7f), Mathf.Cos(r * 1.3f));
        }
    }
}
