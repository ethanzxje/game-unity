using System;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>The set on the table takes over while present, regardless of additive scene load order.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Radio Speaker Anchor", fileName = "RadioSpeakerAnchor")]
    public sealed class RadioSpeakerAnchor : ScriptableObject
    {
        [NonSerialized] private RadioSpeaker carried;
        [NonSerialized] private RadioSpeaker table;

        public RadioSpeaker Speaker => table != null ? table : carried;

        public void Set(RadioSpeaker value)
        {
            if (value.Carried) carried = value;
            else table = value;
        }

        public void Clear(RadioSpeaker value)
        {
            if (table == value) table = null;
            if (carried == value) carried = null;
        }
    }
}
