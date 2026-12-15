using MyVrGame.Core.Events;
using UnityEngine;
using UnityEngine.Audio;

namespace MyVrGame.Radio
{
    /// <summary>
    /// Ducks music and ambience while the father speaks (05-audio.md Mix; user decision 2026-12-13: an AudioMixer with
    /// the groups Music / Ambience / SFX / Voice): <c>radioSpeaking</c> true → snapshot "FatherSpeaking" (Music and
    /// Ambience −6 dB) over the attack time, false → "Normal" over the release time. Persistent scene; no per-frame work.
    /// </summary>
    public sealed class RadioMixDucker : MonoBehaviour
    {
        [SerializeField] private BoolEventChannel radioSpeaking;
        [SerializeField] private AudioMixerSnapshot normal;
        [SerializeField] private AudioMixerSnapshot speaking;
        [Tooltip("Time to reach the ducked level when the father starts (static included), s.")]
        [SerializeField] private float attackSeconds = 0.2f;
        [Tooltip("Time back to the normal level after he stops, s.")]
        [SerializeField] private float releaseSeconds = 0.6f;

        /// <summary>True while the ducked snapshot is the target (tests).</summary>
        public bool Ducked { get; private set; }

        private void OnEnable()
        {
            if (radioSpeaking != null)
            {
                radioSpeaking.Raised += OnSpeaking;
            }
        }

        private void OnDisable()
        {
            if (radioSpeaking != null)
            {
                radioSpeaking.Raised -= OnSpeaking;
            }
            if (Ducked && normal != null)
            {
                normal.TransitionTo(0f);
            }
            Ducked = false;
        }

        private void OnSpeaking(bool on)
        {
            Ducked = on;
            AudioMixerSnapshot target = on ? speaking : normal;
            if (target != null)
            {
                target.TransitionTo(on ? attackSeconds : releaseSeconds);
            }
        }
    }
}
