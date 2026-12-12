using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>The ending ship's turn away from the reef: smooth yaw from start to end over a duration.</summary>
    public static class ShipTurn
    {
        public static float Yaw(float startYaw, float endYaw, float timeSinceTurn, float duration)
        {
            float t = duration > 0f ? Mathf.Clamp01(timeSinceTurn / duration) : 1f;
            return Mathf.Lerp(startYaw, endYaw, Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
