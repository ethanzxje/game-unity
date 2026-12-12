namespace MyVrGame.Puzzle
{
    /// <summary>Button that grabs (02-gameplay.md "Controls and interactions": Grip for objects, Trigger for fine actions).</summary>
    public enum GrabButton
    {
        Grip,
        Trigger,

        /// <summary>Either button takes and holds it (user 2026-12-12 on the headset: the match could not be taken with Grip).</summary>
        Either,
    }
}
