namespace MyVrGame.Puzzle
{
    /// <summary>Scripted father lines of the lamp puzzle (02-gameplay.md §5 "Feedback when correct", order mix-ups).</summary>
    public enum PuzzleLine
    {
        WickOutFrameEmpty,
        MatchesDamp,
        WickPraise,
        RingPraise,
        FaceTheSea,
        LensReadyNoFire,
        FireNoLens,
        /// <summary>Scene 4, after the lamp-room fade: the room is as it was, only the flame went out long ago.</summary>
        RoomUnchanged,
        RingOrder,
    }
}
