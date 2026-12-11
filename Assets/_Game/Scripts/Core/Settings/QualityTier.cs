namespace MyVrGame.Core.Settings
{
    /// <summary>Graphics quality tier (09-performance.md "Quality tiers").</summary>
    public enum QualityTier
    {
        Low,
        Medium,
        High,
        /// <summary>First launch: resolved once to the device default by <see cref="QualityTierDefaults"/>. Appended: keeps saved values.</summary>
        Auto,
    }
}
