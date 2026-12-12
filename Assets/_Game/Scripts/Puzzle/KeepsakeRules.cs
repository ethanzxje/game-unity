namespace MyVrGame.Puzzle
{
    /// <summary>Timing of scenes 6–7 (02-gameplay.md §6, 03-content.md §3); copied from <see cref="PuzzleTuning"/>.</summary>
    public struct KeepsakeRules
    {
        /// <summary>Silence after the light before "I left something for you", s ("a few seconds").</summary>
        public float LeftSomethingDelay;
        /// <summary>Light music length = scene 6 length, s (15–20 s).</summary>
        public float LightSequenceSeconds;
        /// <summary>Box continuously in view before scene 7 starts, s (~1 s).</summary>
        public float ViewSeconds;
        /// <summary>"Remember this music box?" → "Wind it up", s (3 s).</summary>
        public float WindLineDelay;
        /// <summary>Key notches per full turn (click + 0.15 / 15 ms haptic each).</summary>
        public int Notches;
        /// <summary>Key rotation that starts the tune, degrees (one full turn).</summary>
        public float FullTurnDegrees;

        public static KeepsakeRules Default => new KeepsakeRules
        {
            LeftSomethingDelay = 6f,
            LightSequenceSeconds = 18f,
            ViewSeconds = 1f,
            WindLineDelay = 3f,
            Notches = 12,
            FullTurnDegrees = 360f,
        };
    }
}
