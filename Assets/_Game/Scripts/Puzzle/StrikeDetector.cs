using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>One short flare per deliberate pass of the head along either side of the sleeve.</summary>
    public sealed class StrikeDetector
    {
        private const float MinTravel = .012f;
        private readonly float maxDistance;
        private readonly float minSpeed;
        private readonly float sparkSeconds;
        private bool inPass;
        private float travel;

        public StrikeDetector(float maxDistance, float minSpeed, float sparkSeconds)
        {
            this.maxDistance = maxDistance;
            this.minSpeed = minSpeed;
            this.sparkSeconds = sparkSeconds;
        }

        public float SecondsLeft { get; private set; }
        public bool SparkActive => SecondsLeft > 0f;

        // In the moving strip frame +Z runs along the box, +Y points out. Clip the segment, not just its end.
        public bool Sweep(Vector3 from, Vector3 to, float width, float halfLength, float dt)
        {
            if (dt <= 0f) return false;
            SecondsLeft = Mathf.Max(0f, SecondsLeft - dt);
            if (width > 0f && to.y < -width * .5f)
            {
                from.y = -width - from.y;
                to.y = -width - to.y;
            }
            Vector3 delta = to - from;
            float enter = 0f, exit = 1f;
            if (!Clip(from.x, delta.x, -.014f, .014f, ref enter, ref exit) ||
                !Clip(from.y, delta.y, -.003f, maxDistance, ref enter, ref exit) ||
                !Clip(from.z, delta.z, -halfLength, halfLength, ref enter, ref exit))
            {
                inPass = false;
                travel = 0f;
                return false;
            }
            if (inPass || SparkActive) return false;
            if (Mathf.Abs(delta.z) < minSpeed * dt || delta.z * delta.z < delta.x * delta.x + delta.y * delta.y)
            {
                travel = 0f;
                return false;
            }
            // A new contact cannot complete a short swipe that already left the strip.
            if (enter > 0f) travel = 0f;
            travel += (exit - enter) * delta.z;
            if (Mathf.Abs(travel) < MinTravel) return false;
            inPass = true;
            SecondsLeft = sparkSeconds;
            return true;
        }

        private static bool Clip(float origin, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < 1e-6f) return origin >= min && origin <= max;
            float a = (min - origin) / delta, b = (max - origin) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }

        public void BreakContact(float dt)
        {
            inPass = false;
            travel = 0f;
            SecondsLeft = Mathf.Max(0f, SecondsLeft - dt);
        }

        public void Reset() => BreakContact(SecondsLeft);
    }
}
