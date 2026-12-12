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
        [Tooltip("What the line says (design meaning, from father_lines.csv); shown nowhere in the game.")]
        public string meaning = "";
    }
}
