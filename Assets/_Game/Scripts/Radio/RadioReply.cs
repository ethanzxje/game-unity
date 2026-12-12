namespace MyVrGame.Radio
{
    /// <summary>
    /// What the father says, as up to three line keys played back to back (e.g. an opener + a hint, or the I18 opener
    /// + the two keys said last). A struct so answering does not allocate.
    /// </summary>
    public readonly struct RadioReply
    {
        /// <summary>Most keys in one reply.</summary>
        public const int MaxKeys = 3;

        public readonly RadioIntent Intent;
        public readonly int Count;
        private readonly string key0;
        private readonly string key1;
        private readonly string key2;

        public RadioReply(RadioIntent intent, string a, string b = null, string c = null)
        {
            Intent = intent;
            key0 = a;
            key1 = b;
            key2 = c;
            Count = a == null ? 0 : b == null ? 1 : c == null ? 2 : 3;
        }

        /// <summary>True when the father says nothing.</summary>
        public bool IsEmpty => Count == 0;

        /// <summary>Key <paramref name="index"/> (0 … Count-1).</summary>
        public string this[int index] => index == 0 ? key0 : index == 1 ? key1 : index == 2 ? key2 : null;

        /// <summary>Keys joined by " + " (tests and logs).</summary>
        public override string ToString()
        {
            return Count == 0 ? "(silent)" : Count == 1 ? key0 : Count == 2 ? key0 + " + " + key1 : key0 + " + " + key1 + " + " + key2;
        }
    }
}
