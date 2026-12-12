namespace MyVrGame.UI
{
    /// <summary>
    /// Analog trigger → press / release with hysteresis (06-ui-ux.md "Ray": press &gt; 0.55, release &lt; 0.35), so
    /// a trigger resting near one threshold does not chatter. Plain C#.
    /// </summary>
    public sealed class TriggerEdge
    {
        public const float PressAt = 0.55f;
        public const float ReleaseAt = 0.35f;

        public bool Held { get; private set; }
        /// <summary>True only on the update the trigger went down.</summary>
        public bool Pressed { get; private set; }
        /// <summary>True only on the update the trigger came back up.</summary>
        public bool Released { get; private set; }

        public void Update(float value)
        {
            Pressed = false;
            Released = false;
            if (!Held && value >= PressAt)
            {
                Held = true;
                Pressed = true;
            }
            else if (Held && value <= ReleaseAt)
            {
                Held = false;
                Released = true;
            }
        }

        public void Reset()
        {
            Held = false;
            Pressed = false;
            Released = false;
        }
    }
}
