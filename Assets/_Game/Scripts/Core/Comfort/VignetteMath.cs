using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Core.Comfort
{
    /// <summary>
    /// Comfort vignette numbers (07-comfort.md "Vignette on foot"): strength follows the motion share (1 at any walking
    /// speed); the clear and fully dark angles (degrees from the view centre) depend on the level. Low 30° → 45° sits
    /// inside the Quest 3 per-eye field of view (≈ 45–55° half-angles), so it is seen; High 22° → 36°.
    /// </summary>
    public static class VignetteMath
    {
        /// <summary>Strength 0..1 for a motion share 0..1 (speed / full speed). Off → 0; NaN → 0.</summary>
        public static float Strength(float motionShare, VignetteLevel level)
        {
            if (level == VignetteLevel.Off || float.IsNaN(motionShare))
            {
                return 0f;
            }
            return Mathf.Clamp01(motionShare);
        }

        /// <summary>Clear up to <paramref name="clearDegrees"/>, fully dark from <paramref name="darkDegrees"/>.</summary>
        public static void Angles(VignetteLevel level, out float clearDegrees, out float darkDegrees)
        {
            if (level == VignetteLevel.High)
            {
                clearDegrees = 22f;
                darkDegrees = 36f;
                return;
            }
            clearDegrees = 30f;
            darkDegrees = 45f;
        }
    }
}
