namespace MyVrGame.LampRoom
{
    /// <summary>
    /// Plain C# light level of the beacon (0 = dark, 1 = full). Changes linearly over <see cref="RampSeconds"/>, never
    /// faster than <see cref="MinRampSeconds"/> (03-content.md: the light ramps up over ≥ 2 s, no intensity change
    /// faster than 3 Hz — a single linear ramp never flickers). No allocations.
    /// </summary>
    public sealed class BeaconRamp
    {
        /// <summary>Shortest allowed ramp from dark to full, seconds (03-content.md).</summary>
        public const float MinRampSeconds = 2f;

        /// <summary>Create a ramp; <paramref name="rampSeconds"/> below 2 s is raised to 2 s.</summary>
        public BeaconRamp(float rampSeconds = MinRampSeconds, bool startLit = false)
        {
            RampSeconds = rampSeconds > MinRampSeconds ? rampSeconds : MinRampSeconds;
            Lit = startLit;
            Level = startLit ? 1f : 0f;
        }

        /// <summary>Seconds from dark to full (and back).</summary>
        public float RampSeconds { get; }

        /// <summary>Target state.</summary>
        public bool Lit { get; private set; }

        /// <summary>Current level, 0..1.</summary>
        public float Level { get; private set; }

        /// <summary>True once the level has reached the target.</summary>
        public bool IsSettled => Level == (Lit ? 1f : 0f);

        /// <summary>Set the target state; the level follows in <see cref="Step"/>.</summary>
        public void SetLit(bool lit)
        {
            Lit = lit;
        }

        /// <summary>Advance by <paramref name="deltaTime"/> seconds; returns the new level.</summary>
        public float Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return Level;
            }
            float d = deltaTime / RampSeconds;
            float l = Lit ? Level + d : Level - d;
            Level = l < 0f ? 0f : (l > 1f ? 1f : l);
            return Level;
        }
    }
}
