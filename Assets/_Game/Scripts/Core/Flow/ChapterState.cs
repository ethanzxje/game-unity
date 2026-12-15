namespace MyVrGame.Core.Flow
{
    /// <summary>States of the Chapter 1 demo flow (02-gameplay.md "Demo flow (GameFlow states)").</summary>
    public enum ChapterState
    {
        None,
        Intro,
        IntoBoat,
        RowToLighthouse,
        Docking,
        Puzzle,
        LightOn,
        FindKeepsake,
        Keepsake,
        Memory,
        Ending,
        Title,
        /// <summary>The start screen (Start / Settings / Quit). Appended: keeps the values above (broadcast as ints).</summary>
        StartScreen,
    }
}
