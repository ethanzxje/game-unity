namespace MyVrGame.Core.Events
{
    /// <summary>One subtitle of the father's voice: the spoken text and how long the voice lasts, s.</summary>
    public readonly struct Subtitle
    {
        public readonly string Text;
        public readonly float Seconds;

        public Subtitle(string text, float seconds)
        {
            Text = text;
            Seconds = seconds;
        }
    }
}
