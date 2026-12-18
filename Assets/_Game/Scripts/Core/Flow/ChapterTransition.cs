namespace MyVrGame.Core.Flow
{
    /// <summary>Result of <see cref="ChapterFlow.Handle"/>: did the state change, and what GameFlow must do.</summary>
    public readonly struct ChapterTransition
    {
        public readonly bool Changed;
        public readonly ChapterState From;
        public readonly ChapterState To;
        public readonly SceneAction Action;
        public readonly string Scene;
        /// <summary>Fade out (and in) duration for the scene action, s.</summary>
        public readonly float FadeSeconds;

        public ChapterTransition(ChapterState from, ChapterState to, SceneAction action, string scene, float fadeSeconds)
        {
            Changed = true;
            From = from;
            To = to;
            Action = action;
            Scene = scene;
            FadeSeconds = fadeSeconds;
        }
    }
}
