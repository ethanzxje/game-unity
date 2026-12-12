namespace MyVrGame.UI
{
    /// <summary>How a guide card learns that its action was done (tab guide, column "hidden when").</summary>
    public enum GuideDoneRule
    {
        /// <summary>The object that teaches it raises the guide-done channel with the card id.</summary>
        External,
        /// <summary>A on the right controller held at least 1 s, then released (G01, talk to the radio).</summary>
        RightPrimaryHoldRelease,
    }
}
