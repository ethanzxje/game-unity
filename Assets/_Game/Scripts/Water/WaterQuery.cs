using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// The water as physics sees it: still level + waves + current, combined. Plain C# (no Unity objects), shared by
    /// hull and blade forces so the boat and the paddle feel the same water the eye sees. No allocation per call.
    /// The level is required (a missing level would float everything at Y = 0 silently); missing waves or current
    /// fall back to calm, still water.
    /// </summary>
    public sealed class WaterQuery
    {
        private readonly IWaveField waves;
        private readonly IWaterLevel level;
        private readonly ICurrentField current;

        public WaterQuery(IWaveField waves, IWaterLevel level, ICurrentField current)
        {
            if (level == null)
            {
                throw new System.ArgumentNullException(nameof(level));
            }
            this.waves = waves;
            this.level = level;
            this.current = current;
        }

        /// <summary>Flat, still water at <paramref name="levelY"/> (tests, fallback).</summary>
        public static WaterQuery Flat(float levelY)
        {
            return new WaterQuery(null, new ConstantWaterLevel(levelY), null);
        }

        public IWaveField Waves => waves;
        public bool HasSea1Surface => waves is Sea1CombinedWaves;
        public IWaterLevel Level => level;
        public ICurrentField Current => current;

        /// <summary>Water at world (x, z) and water time <paramref name="t"/> (s, <see cref="WaterTime"/>).</summary>
        public void Sample(float x, float z, float t, out WaterPoint point)
        {
            WaveSample w;
            if (waves != null)
            {
                waves.Sample(x, z, t, out w);
            }
            else
            {
                w = WaveSample.Calm;
            }
            float still = level.LevelAt(x, z);
            Vector2 c = current != null ? current.VelocityAt(x, z) : Vector2.zero;
            point.SurfaceY = still + w.Height;
            point.Normal = w.Normal;
            point.Velocity = new Vector3(w.OrbitalVelocity.x + c.x, w.OrbitalVelocity.y, w.OrbitalVelocity.z + c.y);
        }
    }
}
