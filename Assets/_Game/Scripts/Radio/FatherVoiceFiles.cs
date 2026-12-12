namespace MyVrGame.Radio
{
    /// <summary>
    /// File names of the father's recorded lines (docs/game/05-audio.md, Voice production): one WAV per recording of
    /// father_lines.tsv, written by tools/audio/make_father_voice.py and wired by the chapter assets builder. The same
    /// rule lives in that script.
    /// </summary>
    public static class FatherVoiceFiles
    {
        /// <summary>Folder of the recordings, under the game's root folder in Assets.</summary>
        public const string Folder = "Audio/Voice/Father";

        public const string Prefix = "VO_Father_";

        /// <summary>
        /// File name (no extension) of recording <paramref name="variant"/> (0 = the first) of line
        /// <paramref name="lineId"/>: dots become underscores, variants count from 1 (intro.1, 0 → VO_Father_intro_1_1).
        /// </summary>
        public static string Name(string lineId, int variant)
        {
            return Prefix + (lineId ?? "").Replace('.', '_') + "_" + (variant + 1);
        }
    }
}
