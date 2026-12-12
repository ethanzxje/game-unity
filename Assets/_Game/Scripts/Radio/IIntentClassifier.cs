namespace MyVrGame.Radio
{
    /// <summary>
    /// Turns what the player said into an intent (02-gameplay.md §9: an LLM in the full design). Only the stub exists:
    /// no Voice SDK and no LLM service are installed or called without the user's OK.
    /// </summary>
    public interface IIntentClassifier
    {
        Intent Classify(string transcript);
    }
}
