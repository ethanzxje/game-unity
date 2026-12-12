using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>
    /// The father's pre-recorded lines (02-gameplay.md §9: ~90–110 lines, variants per intent and step). Built from
    /// Data/Radio/father_lines.csv by the radio builder; placeholder clips until the voice is recorded (PENDING User).
    /// Lookups are linear and allocation-free.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Radio/Line Table", fileName = "FatherLines")]
    public sealed class RadioLineTable : ScriptableObject
    {
        [SerializeField] private RadioLineEntry[] entries = new RadioLineEntry[0];
        [SerializeField] private AudioClip staticBurst;
        [SerializeField] private AudioClip click;

        public int Count => entries.Length;
        public AudioClip StaticBurst => staticBurst;
        public AudioClip Click => click;
        public RadioLineEntry Entry(int index) => entries[index];

        /// <summary>Index of the line <paramref name="id"/>, or −1.</summary>
        public int Find(string id)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Index of the hint line for (<paramref name="step"/>, <paramref name="level"/>), or −1.</summary>
        public int FindHint(string step, int level)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].level == level && entries[i].step == step)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Builder only: replace the content.</summary>
        public void Configure(RadioLineEntry[] lines, AudioClip burst, AudioClip clickClip)
        {
            entries = lines;
            staticBurst = burst;
            click = clickClip;
        }
    }
}
