using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// "Light comes on" (03-content.md §3): on <c>lightIsLit</c> the flame flares, the beam turns on and sweeps the sea,
    /// the light music plays and the room shifts from cold to warm (lamp yellow #F4C66B, amber #B87936) over
    /// <c>warmSeconds</c>. Before that the room is cold and dim. 0 allocations per frame.
    /// </summary>
    public sealed class LampRoomLighting : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel lightIsLit;
        [SerializeField] private Light fill;
        [SerializeField] private Color coldFill = new Color32(0x80, 0x7C, 0xA8, 0xFF);
        [SerializeField] private Color warmFill = new Color32(0xF4, 0xC6, 0x6B, 0xFF);
        [SerializeField] private float coldIntensity = 0.6f;
        [SerializeField] private float warmIntensity = 1.4f;
        [SerializeField] private Light lamp;
        [SerializeField] private bool localFlameOwnsLamp;
        [SerializeField] private float lampIntensity = 2.5f;
        [SerializeField] private float flareIntensity = 6f;
        [Tooltip("Beam root on the lens frame: turned on when lit and swept about the vertical.")]
        [SerializeField] private Transform beam;
        [Tooltip("Sweep half-angle around the sea direction, degrees.")]
        [SerializeField] private float sweepDegrees = 20f;
        [Tooltip("Sweep period, s (≤ 10 °/s at the centre for 20° / 12 s).")]
        [SerializeField] private float sweepPeriod = 12f;
        [SerializeField] private Renderer sea;
        [SerializeField] private Color coldSea = new Color32(0x03, 0x21, 0x41, 0xFF);
        [SerializeField] private Color warmSea = new Color32(0xB8, 0x79, 0x36, 0xFF);
        [SerializeField] private float warmSeconds = 4f;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource flameBurst;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private Material seaMaterial;
        private bool warm;
        private bool lit;
        private float t;

        public bool IsLit => lit;

        /// <summary>0 = cold, 1 = fully warm.</summary>
        public float Warmth => lit ? Mathf.Clamp01(t / Mathf.Max(0.01f, warmSeconds)) : 0f;

        private void Awake()
        {
            if (sea != null)
            {
                // Own instance (not a property block): keeps the sea renderer SRP-Batcher compatible.
                seaMaterial = sea.material;
            }
            if (beam != null)
            {
                beam.gameObject.SetActive(false);
            }
            if (!localFlameOwnsLamp && lamp != null)
            {
                lamp.enabled = false;
            }
            Apply(0f);
        }

        private void OnEnable()
        {
            if (lightIsLit != null)
            {
                lightIsLit.Raised += OnLit;
            }
        }

        private void OnDisable()
        {
            if (lightIsLit != null)
            {
                lightIsLit.Raised -= OnLit;
            }
        }

        private void OnLit()
        {
            if (lit)
            {
                return;
            }
            lit = true;
            t = 0f;
            if (beam != null)
            {
                beam.gameObject.SetActive(true);
            }
            if (!localFlameOwnsLamp && lamp != null)
            {
                lamp.enabled = true;
            }
            if (music != null)
            {
                music.Play();
            }
            if (flameBurst != null)
            {
                flameBurst.Play();
            }
        }

        private void Update()
        {
            if (!lit)
            {
                return;
            }
            t += Time.deltaTime;
            if (!warm)
            {
                float w = Warmth;
                Apply(w);
                warm = w >= 1f && t >= 1f;
            }
            if (!localFlameOwnsLamp && lamp != null && t <= 1.1f)
            {
                // Flare in the first second, then settle.
                lamp.intensity = Mathf.Lerp(flareIntensity, lampIntensity, Mathf.Clamp01(t));
            }
            if (beam != null)
            {
                float yaw = sweepDegrees * Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, sweepPeriod));
                beam.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private void Apply(float w)
        {
            if (fill != null)
            {
                fill.color = Color.Lerp(coldFill, warmFill, w);
                fill.intensity = Mathf.Lerp(coldIntensity, warmIntensity, w);
            }
            if (seaMaterial != null)
            {
                seaMaterial.SetColor(BaseColorId, Color.Lerp(coldSea, Color.Lerp(coldSea, warmSea, 0.5f), w));
            }
        }

        private void OnDestroy()
        {
            if (seaMaterial != null)
            {
                Destroy(seaMaterial);
            }
        }
    }
}
