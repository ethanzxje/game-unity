namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Detects a match strike: the head passes the striker close and fast enough (open question values: 2 cm,
    /// 0.3 m/s), one strike per pass, and keeps the spark alive for the spark duration (02-gameplay.md §5: 1 s).
    /// </summary>
    public sealed class StrikeDetector
    {
        private readonly float maxDistance;
        private readonly float minSpeed;
        private readonly float sparkSeconds;
        private bool inPass;
        private float sparkLeft;

        public StrikeDetector(float maxDistance, float minSpeed, float sparkSeconds)
        {
            this.maxDistance = maxDistance;
            this.minSpeed = minSpeed;
            this.sparkSeconds = sparkSeconds;
        }

        public bool SparkActive => sparkLeft > 0f;

        /// <summary>Per frame: head distance to the striker (m) and head speed along it (m/s). True on a new strike.</summary>
        public bool Update(float distance, float speed, float deltaTime)
        {
            sparkLeft = sparkLeft > deltaTime ? sparkLeft - deltaTime : 0f;
            bool close = distance <= maxDistance;
            if (!close)
            {
                inPass = false;
                return false;
            }
            if (inPass || speed < minSpeed)
            {
                return false;
            }
            inPass = true;
            sparkLeft = sparkSeconds;
            return true;
        }

        /// <summary>Forget the current pass (match dropped).</summary>
        public void Reset()
        {
            inPass = false;
        }
    }
}
