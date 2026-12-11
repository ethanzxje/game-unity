using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// When the boat leaves a V wake (02-gameplay.md: "Boat moving &gt; 1 m/s → small V wake"): above
    /// <see cref="minSpeed"/> a pair of ripples every <see cref="interval"/> s, strength growing with speed up to the
    /// 2.5 m/s cap. Plain C#, no allocation.
    /// </summary>
    public sealed class BoatWakeLogic
    {
        private readonly float minSpeed;
        private readonly float maxSpeed;
        private readonly float interval;
        private float timer;

        public BoatWakeLogic(float minSpeed = 1f, float maxSpeed = 2.5f, float interval = 0.35f)
        {
            this.minSpeed = minSpeed;
            this.maxSpeed = maxSpeed;
            this.interval = Mathf.Max(0.01f, interval);
        }

        /// <summary>Advance by <paramref name="dt"/> at forward speed <paramref name="speed"/>; true = spawn a pair now.</summary>
        public bool Step(float speed, float dt, out float strength)
        {
            strength = 0f;
            if (speed <= minSpeed)
            {
                timer = 0f;
                return false;
            }
            timer += dt;
            if (timer < interval)
            {
                return false;
            }
            timer -= interval;
            strength = Mathf.Lerp(0.35f, 0.8f, Mathf.InverseLerp(minSpeed, maxSpeed, speed));
            return true;
        }
    }
}
