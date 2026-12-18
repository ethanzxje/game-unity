using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>
    /// A spatial speaker on the player's chest or in the lamp-room radio.
    /// </summary>
    [DefaultExecutionOrder(110)] // after RigFollower
    public sealed class RadioSpeaker : MonoBehaviour
    {
        [SerializeField] private RadioSpeakerAnchor anchor;
        [SerializeField] private AudioSource source;
        [SerializeField] private GameObject led;
        [SerializeField] private Transform head;

        public AudioSource Source => source;
        internal bool Carried => head != null;

        private void Awake()
        {
            SetLight(false);
        }

        private void OnEnable()
        {
            PlaceOnChest();
            if (anchor != null)
            {
                anchor.Set(this);
            }
        }

        private void LateUpdate() => PlaceOnChest();

        private void PlaceOnChest()
        {
            // Head pitch and roll must not lift the radio to the player's ear.
            if (head != null)
                transform.position = head.position - .28f * Vector3.up + .14f * transform.parent.right;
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
