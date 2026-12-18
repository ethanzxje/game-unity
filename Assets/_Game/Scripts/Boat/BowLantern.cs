using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>Visual pendulum at the bail. The post and the boat's physics never move with it.</summary>
    public sealed class BowLantern : MonoBehaviour
    {
        private void LateUpdate()
        {
            float t = Time.time;
            transform.localRotation = Quaternion.Euler(3f * Mathf.Sin(2.4f * t), 0f, 4f * Mathf.Sin(1.85f * t));
        }
    }
}
