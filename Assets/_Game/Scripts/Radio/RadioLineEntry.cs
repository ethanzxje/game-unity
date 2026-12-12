using System;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>One line of the father (all its recorded variants). Hint lines carry their step and level.</summary>
    [Serializable]
    public sealed class RadioLineEntry
    {
        public string id = "";
        [Tooltip("Hint lines: the hint context (e.g. puzzle.3); empty for other lines.")]
        public string step = "";
        [Tooltip("Hint lines: 1–3; 0 for other lines.")]
        public int level;
        public AudioClip[] clips = new AudioClip[0];
        [Tooltip("What the line says (design meaning, from father_lines.tsv); shown nowhere in the game.")]
        public string meaning = "";
        [Tooltip("Wording status in father_lines.tsv: FINAL (16-scene-script), SHEET (team sheet O5/O6) or DRAFT (to approve).")]
        public string status = "";
        [Tooltip("Vietnamese wording, one per variant (same order as clips); data only, never shown on screen yet.")]
        public string[] text = new string[0];
        [Tooltip("English wording, one per variant (same order as clips): the words of the recordings (the father speaks English).")]
        public string[] textEn = new string[0];
    }
}
