using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>Haptic pulse for a knock (oar on a rock, hull on the shore), plain C# (02-gameplay.md "Feedback matrix").</summary>
    public static class ImpactHapticMath
    {
        /// <summary>
        /// Amplitude 0..1 for an impact of <paramref name="impulse"/> (N·s): 0 under <paramref name="minImpulse"/>
        /// (resting contact, scraping), then from <paramref name="low"/> up to 1 at <paramref name="fullImpulse"/>.
        /// </summary>
        public static float Amplitude(float impulse, float minImpulse, float fullImpulse, float low)
        {
            if (float.IsNaN(impulse) || impulse < minImpulse)
            {
                return 0f;
            }
            return Mathf.Lerp(low, 1f, Mathf.InverseLerp(minImpulse, fullImpulse, impulse));
        }
    }
}
