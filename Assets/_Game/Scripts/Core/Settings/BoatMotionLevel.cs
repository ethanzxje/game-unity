namespace MyVrGame.Core.Settings
{
    /// <summary>How much of the boat's pitch/roll/heave reaches the view (07-comfort.md): None or Subtle (12.5% pitch/roll, ≤ 1° per axis, 50% heave, ≤ 1.5 cm).</summary>
    public enum BoatMotionLevel
    {
        None,
        Subtle,
    }
}
