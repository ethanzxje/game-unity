using System.Text;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// The one wave definition of a basin: feeds the water shader (through <see cref="WaterShaderParams"/>) and the
    /// CPU <see cref="WaveSampler"/>. 04-art-direction.md "Water": 3–4 Gerstner components, wavelength 0.6–3 m,
    /// total amplitude ≤ 0.04 m, every period divides <see cref="WaterTime.WrapSeconds"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Water/Wave Set", fileName = "WaveSet")]
    public sealed class WaveSet : ScriptableObject
    {
        public const int MaxComponents = 4;
        public const float MinWavelength = 0.6f;
        public const float MaxWavelength = 3f;
        public const float MaxTotalAmplitude = 0.04f;
        /// <summary>Components at least this long (m) move the boat at rest and their yaw reaches the camera ...</summary>
        public const float LongWavelength = 1.5f;
        /// <summary>... so each stays at or below this amplitude (m). 02-gameplay.md "At rest on the lagoon waves".</summary>
        public const float MaxLongAmplitude = 0.005f;

        [SerializeField] private WaveComponent[] components = new WaveComponent[0];

        public int Count => components != null ? Mathf.Min(components.Length, MaxComponents) : 0;

        public WaveComponent this[int index] => components[index];

        /// <summary>Sum of the component amplitudes, m (the largest possible wave height).</summary>
        public float TotalAmplitude
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < Count; i++)
                {
                    sum += components[i].amplitude;
                }
                return sum;
            }
        }

        /// <summary>Replace the components (builders, tests).</summary>
        public void Configure(WaveComponent[] value)
        {
            components = value != null ? (WaveComponent[])value.Clone() : new WaveComponent[0];
        }

        /// <summary>Resolve into <paramref name="dst"/> (length ≥ <see cref="MaxComponents"/>); unused entries are zeroed. Returns the count.</summary>
        public int Resolve(WaveTerm[] dst)
        {
            int n = Count;
            for (int i = 0; i < MaxComponents; i++)
            {
                dst[i] = i < n ? WaveTerm.From(components[i]) : default;
            }
            return n;
        }

        /// <summary>Empty when the set meets the design numbers, else what is wrong.</summary>
        public string Validate()
        {
            var sb = new StringBuilder();
            if (components == null || components.Length < 3 || components.Length > MaxComponents)
            {
                sb.Append("component count must be 3-4; ");
            }
            float orbit = 0f;
            for (int i = 0; i < Count; i++)
            {
                WaveComponent c = components[i];
                if (c.wavelength < MinWavelength || c.wavelength > MaxWavelength)
                {
                    sb.Append("wavelength ").Append(i).Append(" outside 0.6-3 m; ");
                }
                if (c.wavelength >= LongWavelength && c.amplitude > MaxLongAmplitude + 1e-6f)
                {
                    sb.Append("component ").Append(i).Append(" >= 1.5 m long above 5 mm amplitude; ");
                }
                WaveTerm t = WaveTerm.From(c);
                orbit += t.HorizAmp * t.K;
            }
            if (TotalAmplitude > MaxTotalAmplitude + 1e-6f)
            {
                sb.Append("total amplitude above 0.04 m; ");
            }
            if (orbit >= 1f)
            {
                sb.Append("surface folds over itself (sum of steepness·k·A >= 1); ");
            }
            return sb.ToString();
        }
    }
}
