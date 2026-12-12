namespace MyVrGame.Radio
{
    /// <summary>The answer chosen by <see cref="HintSystem.Ask"/>: kind, hint step and level, intent, encouragement.</summary>
    public readonly struct RadioReply
    {
        public readonly ReplyKind Kind;
        public readonly string Step;
        public readonly int Level;
        public readonly Intent Intent;
        public readonly bool Encourage;

        public RadioReply(ReplyKind kind, string step, int level, Intent intent, bool encourage)
        {
            Kind = kind;
            Step = step;
            Level = level;
            Intent = intent;
            Encourage = encourage;
        }
    }
}
