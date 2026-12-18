namespace MyVrGame.Radio
{
    /// <summary>What an A reading means for the radio this frame.</summary>
    public enum PushEdge
    {
        None,
        Press,
        Release,
    }

    /// <summary>
    /// A is both "hold to talk" and "step ashore / back in" (11-open-questions.md; user decision 2026-12-13: the step
    /// wins while it is offered). A press that starts while a step is offered belongs to the step, and so does its
    /// release; a press that started a recording keeps it until release even if a step becomes possible meanwhile.
    /// Plain C#, one reading per frame.
    /// </summary>
    public sealed class PushToTalkGate
    {
        private bool was;
        private bool ignoreRelease;

        public PushEdge Read(bool down, bool stepOffered)
        {
            if (down == was)
            {
                return PushEdge.None;
            }
            was = down;
            if (down)
            {
                ignoreRelease = stepOffered;
                return stepOffered ? PushEdge.None : PushEdge.Press;
            }
            if (ignoreRelease)
            {
                ignoreRelease = false;
                return PushEdge.None;
            }
            return PushEdge.Release;
        }

        /// <summary>After a pause, discard a held press and its release before accepting another question.</summary>
        public void Reset(bool waitForRelease = false)
        {
            was = waitForRelease;
            ignoreRelease = waitForRelease;
        }
    }
}
