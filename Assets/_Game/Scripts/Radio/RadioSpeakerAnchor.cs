using System;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>Runtime anchor: the radio speaker of the loaded content scene registers here; the father's radio (persistent scene) plays through it.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Radio Speaker Anchor", fileName = "RadioSpeakerAnchor")]
    public sealed class RadioSpeakerAnchor : ScriptableObject
    {
        [NonSerialized] private RadioSpeaker speaker;

        public RadioSpeaker Speaker => speaker;

        public void Set(RadioSpeaker value)
        {
            speaker = value;
        }

        public void Clear(RadioSpeaker value)
        {
            if (speaker == value)
            {
                speaker = null;
            }
        }
    }
}
