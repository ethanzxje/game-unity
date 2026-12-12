namespace MyVrGame.Radio
{
    /// <summary>
    /// Offline classifier: the 12 English single words of 01-concept.md (hello, hi, hey, next, hint, help, skip, menu, ok,
    /// thanks, thank you, bye). Empty = I17 (holding A without speaking); anything else = None (→ I02 for the step).
    /// </summary>
    public sealed class StubIntentClassifier : IIntentClassifier
    {
        public Intent Classify(string transcript)
        {
            string t = (transcript ?? "").Trim().ToLowerInvariant();
            switch (t)
            {
                case "": return Intent.I17Unclear;
                case "hello":
                case "hi":
                case "hey": return Intent.I01Greeting;
                case "next": return Intent.I02WhatNext;
                case "help": return Intent.I04PuzzleHelp;
                case "hint":
                case "skip": return Intent.I05HintOrSkip;
                case "menu": return Intent.I07Controls;
                case "ok": return Intent.I06DidIDoRight;
                case "thanks":
                case "thank you":
                case "bye": return Intent.I15ThanksBye;
                default: return Intent.None;
            }
        }
    }
}
