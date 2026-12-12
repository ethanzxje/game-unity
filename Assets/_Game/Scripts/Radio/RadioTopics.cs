namespace MyVrGame.Radio
{
    /// <summary>
    /// Sub-situations inside one intent, told apart by words in the transcript (team sheet O5: I03 straight / turn /
    /// turn around / stuck, I04 dropped something, I05 hint / skip / do it for me, I12 about the father, I20 sad /
    /// happy). English, lower-case phrases matched on whole words.
    /// </summary>
    public static class RadioTopics
    {
        public static readonly string[] TurnAround = { "turn around", "turn back", "turn round", "go back", "reverse", "behind me", "wrong way", "u turn" };
        public static readonly string[] Turn = { "turn", "turning", "left", "go right", "to the right", "steer", "steering" };
        public static readonly string[] Stuck = { "stuck", "not moving", "won't move", "doesn't move", "isn't moving", "spinning", "circles", "circle", "going round" };
        public static readonly string[] Dropped = { "drop", "dropped", "fell", "fall", "fallen", "bug", "glitch", "broken", "broke" };
        public static readonly string[] DoForMe = { "do it for me", "do this for me", "solve it for me", "you do it", "do it yourself", "can you do it", "do it instead" };
        public static readonly string[] Skip = { "skip", "answer", "solution", "give up", "pass", "just tell me" };
        public static readonly string[] AboutFather = { "you like", "your favorite", "your favourite", "afraid", "scared", "about you", "yourself", "you love" };
        public static readonly string[] Sad = { "sad", "cry", "crying", "lonely", "alone", "hurt", "tears", "upset", "depressed" };

        /// <summary>
        /// True when the transcript contains one of the phrases as whole words ("turn" matches "turn left", not
        /// "return"). Case and punctuation ignored.
        /// </summary>
        public static bool Mentions(string transcript, string[] phrases)
        {
            if (string.IsNullOrEmpty(transcript)) return false;
            for (int p = 0; p < phrases.Length; p++)
            {
                if (ContainsWords(transcript, phrases[p])) return true;
            }
            return false;
        }

        private static bool ContainsWords(string text, string phrase)
        {
            int n = text.Length;
            int m = phrase.Length;
            for (int start = 0; start + m <= n; start++)
            {
                if (start > 0 && IsWordChar(text[start - 1])) continue;
                int i = 0;
                while (i < m && Normalize(text[start + i]) == phrase[i]) i++;
                if (i < m) continue;
                if (start + m < n && IsWordChar(text[start + m])) continue;
                return true;
            }
            return false;
        }

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '\'' || c == '\u2019';

        /// <summary>Lower case, curly apostrophe → straight, hyphen → space ("Won’t", "u-turn").</summary>
        private static char Normalize(char c)
        {
            if (c == '\u2019') return '\'';
            if (c == '-') return ' ';
            return char.ToLowerInvariant(c);
        }
    }
}
