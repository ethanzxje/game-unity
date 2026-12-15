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
        private bool ownedByStep;

        public PushEdge Read(bool down, bool stepOffered)
        {
            if (down == was)
            {
                return PushEdge.None;
            }
            was = down;
            if (down)
            {
                ownedByStep = stepOffered;
                return stepOffered ? PushEdge.None : PushEdge.Press;
            }
            if (ownedByStep)
            {
                ownedByStep = false;
                return PushEdge.None;
            }
            return PushEdge.Release;
        }

        /// <summary>Focus loss or the radio silenced: the button counts as up, nothing is sent.</summary>
        public void Reset()
        {
            was = false;
            ownedByStep = false;
        }
    }
}
