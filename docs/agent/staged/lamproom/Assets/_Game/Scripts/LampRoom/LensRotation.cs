namespace MyVrGame.LampRoom
{
    /// <summary>
    /// Plain C# state of the lamp room's Fresnel lens: turns about the vertical axis at
    /// <see cref="DegreesPerSecond"/>, starts and stops with an optional linear ease, and drives the brass crank at
    /// <see cref="CrankRatio"/> times the lens angle. The beam turns with the lens, so the speed is capped at
    /// <see cref="MaxDegreesPerSecond"/> (03-content.md: a rotating beam turns ≤ 10 °/s). No allocations in
    /// <see cref="Step"/>; angles are kept in [0, 360) so long sessions do not lose float precision.
    /// </summary>
    public sealed class LensRotation
    {
        /// <summary>Default lens speed (°/s): a real lighthouse lens turns once every 30–60 s.</summary>
        public const float DefaultDegreesPerSecond = 8f;

        /// <summary>Comfort cap on the lens (and beam) speed, °/s (03-content.md staging rules).</summary>
        public const float MaxDegreesPerSecond = 10f;

        /// <summary>Default crank turns per lens turn.</summary>
        public const float DefaultCrankRatio = 12f;

        /// <summary>Create a lens; values out of range are clamped (speed to [0, 10] °/s, ease and ratio ≥ 0).</summary>
        public LensRotation(float degreesPerSecond = DefaultDegreesPerSecond, float easeSeconds = 0f,
            float crankRatio = DefaultCrankRatio, bool spinning = false)
        {
            DegreesPerSecond = Clamp(degreesPerSecond, 0f, MaxDegreesPerSecond);
            EaseSeconds = easeSeconds > 0f ? easeSeconds : 0f;
            CrankRatio = crankRatio > 0f ? crankRatio : 0f;
            Spinning = spinning;
            Speed = spinning ? DegreesPerSecond : 0f;
        }

        /// <summary>Full lens speed, °/s (clamped to <see cref="MaxDegreesPerSecond"/>).</summary>
        public float DegreesPerSecond { get; }

        /// <summary>Time from standstill to full speed and back (s); 0 = instant start/stop.</summary>
        public float EaseSeconds { get; }

        /// <summary>Crank angle per lens angle.</summary>
        public float CrankRatio { get; }

        /// <summary>Target state: true = spinning up to / at full speed, false = slowing down / stopped.</summary>
        public bool Spinning { get; private set; }

        /// <summary>Current lens speed, °/s (0..<see cref="DegreesPerSecond"/>).</summary>
        public float Speed { get; private set; }

        /// <summary>Lens angle about its vertical axis, degrees in [0, 360).</summary>
        public float Angle { get; private set; }

        /// <summary>Crank angle about its own axis, degrees in [0, 360).</summary>
        public float CrankAngle { get; private set; }

        /// <summary>True while the lens is turning or still has to change speed.</summary>
        public bool IsActive => Speed > 0f || (Spinning && DegreesPerSecond > 0f);

        /// <summary>Spin up (eased when <see cref="EaseSeconds"/> &gt; 0).</summary>
        public void StartSpinning()
        {
            Spinning = true;
        }

        /// <summary>Slow down to a stop (eased when <see cref="EaseSeconds"/> &gt; 0).</summary>
        public void StopSpinning()
        {
            Spinning = false;
        }

        /// <summary>Set the target state; <paramref name="immediate"/> skips the ease (scene start behind a fade).</summary>
        public void SetSpinning(bool on, bool immediate = false)
        {
            Spinning = on;
            if (immediate)
            {
                Speed = on ? DegreesPerSecond : 0f;
            }
        }

        /// <summary>Advance by <paramref name="deltaTime"/> seconds; returns the lens angle turned this step (degrees).</summary>
        public float Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return 0f;
            }
            float target = Spinning ? DegreesPerSecond : 0f;
            float v0 = Speed;
            float delta;
            if (EaseSeconds <= 0f || v0 == target)
            {
                Speed = target;
                delta = target * deltaTime;
            }
            else
            {
                // Linear ease: constant acceleration until the target speed, then constant speed (exact distance).
                float accel = DegreesPerSecond / EaseSeconds;
                float dv = target - v0;
                float tReach = (dv >= 0f ? dv : -dv) / accel;
                if (tReach >= deltaTime)
                {
                    float v1 = v0 + (dv >= 0f ? accel : -accel) * deltaTime;
                    Speed = v1;
                    delta = 0.5f * (v0 + v1) * deltaTime;
                }
                else
                {
                    Speed = target;
                    delta = 0.5f * (v0 + target) * tReach + target * (deltaTime - tReach);
                }
            }
            Angle = Wrap(Angle + delta);
            CrankAngle = Wrap(CrankAngle + delta * CrankRatio);
            return delta;
        }

        private static float Wrap(float degrees)
        {
            float a = degrees % 360f;
            return a < 0f ? a + 360f : a;
        }

        private static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }
    }
}
