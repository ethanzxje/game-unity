namespace MyVrGame.Story
{
    /// <summary>Rowing tutorial steps (02-gameplay.md §2); turn-around is a separate trigger, not a step.</summary>
    public enum TutorialStep
    {
        NotStarted,
        Grip,
        Straight,
        Turn,
        Praise,
        Done,
    }
}
