namespace MyVrGame.UI
{
    /// <summary>
    /// "Held at least N seconds, then released" (guide card G01 hides when A was held ≥ 1 s and released, tab guide).
    /// Plain C#; time is passed in.
    /// </summary>
    public sealed class HoldReleaseDetector
    {
        private readonly float minHoldSeconds;
        private float held;
        private bool down;

        public HoldReleaseDetector(float minHoldSeconds)
        {
            this.minHoldSeconds = minHoldSeconds;
        }

        /// <summary>Feed the button state; true on the update it is released after a long enough hold.</summary>
        public bool Update(bool pressed, float deltaTime)
        {
            if (pressed)
            {
                held = down ? held + deltaTime : 0f;
                down = true;
                return false;
            }
            bool fire = down && held >= minHoldSeconds;
            down = false;
            held = 0f;
            return fire;
        }

        public void Reset()
        {
            down = false;
            held = 0f;
        }
    }
}
