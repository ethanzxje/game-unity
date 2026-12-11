namespace MyVrGame.Controls
{
    /// <summary>
    /// Grip button with hysteresis: held once the analog grip passes <see cref="PressThreshold"/>, released only
    /// below <see cref="ReleaseThreshold"/>, so a hand relaxing slightly on the paddle shaft does not drop it.
    /// </summary>
    public sealed class GripLatch
    {
        /// <summary>Analog grip value that starts a hold.</summary>
        public const float PressThreshold = 0.55f;

        /// <summary>Analog grip value under which a hold ends.</summary>
        public const float ReleaseThreshold = 0.35f;

        /// <summary>True while the grip counts as held.</summary>
        public bool Held { get; private set; }

        /// <summary>Feed the current analog grip value (0..1); returns <see cref="Held"/>.</summary>
        public bool Update(float grip)
        {
            if (Held)
            {
                if (grip < ReleaseThreshold)
                {
                    Held = false;
                }
            }
            else if (grip > PressThreshold)
            {
                Held = true;
            }
            return Held;
        }
    }
}
