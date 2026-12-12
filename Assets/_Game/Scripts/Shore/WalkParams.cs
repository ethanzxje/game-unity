using System;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Walking numbers (02-gameplay.md 4b "On foot", 07-comfort.md): full-stick speed, acceleration (used for both
    /// speeding up and stopping) and the radial stick dead zone.
    /// </summary>
    [Serializable]
    public struct WalkParams
    {
        /// <summary>Full-stick walk speed, m/s.</summary>
        public float MaxSpeed;

        /// <summary>Acceleration and deceleration cap, m/s².</summary>
        public float Acceleration;

        /// <summary>Radial dead zone of the stick (0..1); the rest of the travel is rescaled to 0..1.</summary>
        public float DeadZone;

        /// <summary>Design values: 1.4 m/s, 7 m/s² (0 → full in 0.2 s), dead zone 0.15.</summary>
        public static WalkParams Default => new WalkParams { MaxSpeed = 1.4f, Acceleration = 7f, DeadZone = 0.15f };
    }
}
