using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>Sea1-only directional swells; the small contact-wave asset remains shared with the rowing pool.</summary>
    public sealed class Sea1SwellProfile : ScriptableObject
    {
        public const int Count = 6;
        public const float ProtectFrom = 3.60f;
        public const float ProtectThrough = 9.25f;
        public const float CrestFactor = .105f;
        [SerializeField] private WaveComponent[] waves = new WaveComponent[Count];

        public void Configure(WaveComponent[] source) => waves = (WaveComponent[])source.Clone();

        public WaveTerm[] Terms()
        {
            var result = new WaveTerm[Count];
            for (int i = 0; i < Count && i < waves.Length; i++)
            {
                result[i] = WaveTerm.From(waves[i]);
            }
            return result;
        }
    }
}
