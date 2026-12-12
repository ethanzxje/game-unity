using System;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Walking numbers (02-gameplay.md 4b "On foot", 07-comfort.md): one fixed walk speed (quantized: stopped or
    /// walking, no analog speeds), a near-instant change between them, a stick threshold with hysteresis, slower
    /// back/side steps and a cap on the vertical speed on slopes.
    /// </summary>
    [Serializable]
    public struct WalkParams
    {
        /// <summary>Forward walk speed, m/s (the only forward speed: the stick's travel does not scale it).</summary>
        public float MaxSpeed;

        /// <summary>Acceleration and deceleration cap, m/s² (brief: 0 → walk speed in a few frames).</summary>
        public float Acceleration;

        /// <summary>Stick length (0..1) that starts walking.</summary>
        public float StartThreshold;

        /// <summary>Stick length (0..1) under which walking stops (below <see cref="StartThreshold"/>: hysteresis).</summary>
        public float StopThreshold;

        /// <summary>Speed share for a pure side or back step (forward = 1; blended by the stick's forward part).</summary>
        public float SideBackFactor;

        /// <summary>Largest vertical speed on a slope, m/s: walking slows on a steep ramp so the eye rises no faster.</summary>
        public float MaxVerticalSpeed;

        /// <summary>
        /// Design values (07-comfort.md, user 2026-12-12): 1.4 m/s, 30 m/s² (0 → walk in ≈ 0.05 s), start at 0.35,
        /// stop under 0.2, back/side 60 %, vertical ≤ 0.5 m/s.
        /// </summary>
        public static WalkParams Default => new WalkParams
        {
            MaxSpeed = 1.4f,
            Acceleration = 30f,
            StartThreshold = 0.35f,
            StopThreshold = 0.2f,
            SideBackFactor = 0.6f,
            MaxVerticalSpeed = 0.5f,
        };

        /// <summary>Slowest walking speed (a pure side or back step), m/s.</summary>
        public float MinWalkSpeed => MaxSpeed * SideBackFactor;
    }
}
