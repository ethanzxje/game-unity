using System;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>Runtime anchor: the microphone bridge (persistent scene) registers here; the father's radio reads it.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Voice Input Anchor", fileName = "VoiceInputAnchor")]
    public sealed class VoiceInputAnchor : ScriptableObject
    {
        [NonSerialized] private IVoiceInput input;

        /// <summary>The registered microphone, or null (no bridge: the radio uses its offline stub).</summary>
        public IVoiceInput Input => input;

        public void Set(IVoiceInput value)
        {
            input = value;
        }

        public void Clear(IVoiceInput value)
        {
            if (input == value)
            {
                input = null;
            }
        }
    }
}
