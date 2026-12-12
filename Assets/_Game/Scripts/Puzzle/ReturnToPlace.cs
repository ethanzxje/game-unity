namespace MyVrGame.Puzzle
{
    /// <summary>An object left out of reach returns to its place after a delay (02-gameplay.md §5: 3 s).</summary>
    public sealed class ReturnToPlace
    {
        private readonly float delay;
        private float timer;

        public ReturnToPlace(float delaySeconds)
        {
            delay = delaySeconds;
        }

        /// <summary>Per frame; true once when the object should be put back (the timer then restarts).</summary>
        public bool Update(bool held, bool outOfReach, float deltaTime)
        {
            if (held || !outOfReach)
            {
                timer = 0f;
                return false;
            }
            timer += deltaTime;
            if (timer >= delay)
            {
                timer = 0f;
                return true;
            }
            return false;
        }
    }
}
