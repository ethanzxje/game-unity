using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>
    /// The radio's speaker in a content scene (on the boat, on the lamp-room table): a 3D AudioSource and the small
    /// light that is on while listening and while the father speaks (02-gameplay.md §9 feedback).
    /// </summary>
    public sealed class RadioSpeaker : MonoBehaviour
    {
        [SerializeField] private RadioSpeakerAnchor anchor;
        [SerializeField] private AudioSource source;
        [SerializeField] private GameObject led;

        public AudioSource Source => source;

        private void Awake()
        {
            SetLight(false);
        }

        private void OnEnable()
        {
            if (anchor != null)
            {
                anchor.Set(this);
            }
        }

        private void OnDisable()
        {
            if (anchor != null)
            {
                anchor.Clear(this);
            }
        }

        public void SetLight(bool on)
        {
            if (led != null && led.activeSelf != on)
            {
                led.SetActive(on);
            }
        }

        public void SetVolume(float volume)
        {
            if (source != null)
            {
                source.volume = volume;
            }
        }
    }
}
