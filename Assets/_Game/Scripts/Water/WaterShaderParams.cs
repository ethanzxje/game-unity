using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Pushes the water state into shader globals: the wave terms (the exact numbers the C# <see cref="WaveSampler"/>
    /// uses), the wrapped water time, the still level and the mesh centre / wave fade distances. Cached property IDs,
    /// preallocated scratch: no allocation per call. Global names match <c>WaterWaves.hlsl</c>.
    /// </summary>
    public sealed class WaterShaderParams
    {
        private static readonly int[] WaveA =
        {
            Shader.PropertyToID("_WaveA0"), Shader.PropertyToID("_WaveA1"),
            Shader.PropertyToID("_WaveA2"), Shader.PropertyToID("_WaveA3"),
        };

        private static readonly int[] WaveB =
        {
            Shader.PropertyToID("_WaveB0"), Shader.PropertyToID("_WaveB1"),
            Shader.PropertyToID("_WaveB2"), Shader.PropertyToID("_WaveB3"),
        };

        private static readonly int TimeId = Shader.PropertyToID(WaterTime.ShaderGlobal);
        private static readonly int LevelId = Shader.PropertyToID("_WaterLevel");
        private static readonly int CenterId = Shader.PropertyToID("_WaterCenter");
        private static readonly int CurrentId = Shader.PropertyToID(CurrentGlobal);

        /// <summary>Shader global: 1 = draw the baked current (lane tint, streaks, ripple advection), 0 = no current.</summary>
        public const string CurrentGlobal = "_WaterCurrent";

        private readonly WaveTerm[] scratch = new WaveTerm[WaveSet.MaxComponents];

        /// <summary>Push the wave terms of <paramref name="set"/> (zero terms for unused slots).</summary>
        public void PushWaves(WaveSet set)
        {
            set.Resolve(scratch);
            for (int i = 0; i < WaveSet.MaxComponents; i++)
            {
                Shader.SetGlobalVector(WaveA[i], scratch[i].PackA());
                Shader.SetGlobalVector(WaveB[i], scratch[i].PackB());
            }
        }

        /// <summary>Push the wrapped water time (s).</summary>
        public void PushTime(float waterTime)
        {
            Shader.SetGlobalFloat(TimeId, waterTime);
        }

        /// <summary>Push the still water level (world Y, m).</summary>
        public void PushLevel(float levelY)
        {
            Shader.SetGlobalFloat(LevelId, levelY);
        }

        /// <summary>Push whether the scene's water has a current. The flow texture is shared by every scene, so a scene
        /// without a current (Sea1) must switch the baked lane off or it shows as a pale stripe across the open sea.</summary>
        public void PushCurrent(bool hasCurrent)
        {
            Shader.SetGlobalFloat(CurrentId, hasCurrent ? 1f : 0f);
        }

        /// <summary>Push the wave fade centre (world x, z) and the distances where waves start / finish fading out.</summary>
        public void PushCenter(float x, float z, float fadeStart, float fadeEnd)
        {
            Shader.SetGlobalVector(CenterId, new Vector4(x, z, fadeStart, fadeEnd));
        }
    }
}
