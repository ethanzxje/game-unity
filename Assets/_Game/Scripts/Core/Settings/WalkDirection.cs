namespace MyVrGame.Core.Settings
{
    /// <summary>Which heading the left stick walks along on foot (07-comfort.md, Meta "direction mapping").</summary>
    public enum WalkDirection
    {
        /// <summary>Where the head looks, all the time (looking around while walking steers).</summary>
        Look,

        /// <summary>Where the head looked when the stick was pushed; looking around afterwards does not steer.</summary>
        LookAtStart,
    }
}
