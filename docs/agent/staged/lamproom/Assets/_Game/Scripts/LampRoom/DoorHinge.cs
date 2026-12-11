namespace MyVrGame.LampRoom
{
    /// <summary>
    /// Plain C# state of a hinged door: swings from closed (0°) towards <see cref="OpenAngle"/> or back at no more
    /// than <see cref="MaxDegreesPerSecond"/>. Open / close / toggle only change the target; <see cref="Step"/> moves
    /// the angle. No allocations.
    /// </summary>
    public sealed class DoorHinge
    {
        /// <summary>Default open angle (°); the lamp room door opens outwards onto the balcony (sign per model).</summary>
        public const float DefaultOpenAngle = -100f;

        /// <summary>Default max swing speed, °/s.</summary>
        public const float DefaultDegreesPerSecond = 120f;

        /// <summary>Create a hinge; the open angle is clamped to [-180, 180], speed ≤ 0 means instant.</summary>
        public DoorHinge(float openAngle = DefaultOpenAngle, float maxDegreesPerSecond = DefaultDegreesPerSecond,
            bool startOpen = false)
        {
            OpenAngle = openAngle < -180f ? -180f : (openAngle > 180f ? 180f : openAngle);
            MaxDegreesPerSecond = maxDegreesPerSecond > 0f ? maxDegreesPerSecond : 0f;
            IsOpen = startOpen;
            Angle = startOpen ? OpenAngle : 0f;
        }

        /// <summary>Angle of the fully open door, degrees from closed.</summary>
        public float OpenAngle { get; }

        /// <summary>Max swing speed, °/s; 0 = jump to the target.</summary>
        public float MaxDegreesPerSecond { get; }

        /// <summary>Target state: true = opening / open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Current angle from closed, degrees.</summary>
        public float Angle { get; private set; }

        /// <summary>Angle the door is moving to.</summary>
        public float TargetAngle => IsOpen ? OpenAngle : 0f;

        /// <summary>True while the door has not reached its target.</summary>
        public bool IsMoving => Angle != TargetAngle;

        /// <summary>Open the door.</summary>
        public void Open()
        {
            IsOpen = true;
        }

        /// <summary>Close the door.</summary>
        public void Close()
        {
            IsOpen = false;
        }

        /// <summary>Reverse the target (also mid-swing).</summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
        }

        /// <summary>Advance by <paramref name="deltaTime"/> seconds; returns the new angle.</summary>
        public float Step(float deltaTime)
        {
            float target = TargetAngle;
            if (MaxDegreesPerSecond <= 0f)
            {
                Angle = target;
                return Angle;
            }
            if (deltaTime <= 0f)
            {
                return Angle;
            }
            float maxDelta = MaxDegreesPerSecond * deltaTime;
            float diff = target - Angle;
            Angle = diff > maxDelta ? Angle + maxDelta : (diff < -maxDelta ? Angle - maxDelta : target);
            return Angle;
        }
    }
}
