using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// The water of a content scene as physics sees it: builds the <see cref="WaterQuery"/> (waves from the
    /// <see cref="WaveSet"/>, still level, current lane) and registers it in the <see cref="WaterAnchor"/> while
    /// enabled. Boat and paddle read the anchor, never this component. Thin bridge; the logic is in
    /// <see cref="WaveSampler"/>, <see cref="ConstantWaterLevel"/>, <see cref="CurrentField"/>.
    /// </summary>
    public sealed class WaterSource : MonoBehaviour
    {
        [SerializeField] private WaterAnchor anchor;
        [SerializeField] private WaveSet waveSet;
        [SerializeField] private Sea1SwellDriver sea1Swells;
        [SerializeField] private float levelY;
        [SerializeField] private CurrentLaneSettings lane;

        private WaterQuery query;

        public WaveSet Waves => waveSet;
        public float LevelY => levelY;
        public WaterQuery Query => query;

        /// <summary>True when this scene's water has the current lane (physics and the baked flow the shader draws).</summary>
        public bool HasCurrent => lane.enabled;

        /// <summary>The query the anchor holds while enabled (built on demand, so tests can read it without a scene).</summary>
        public WaterQuery BuildQuery()
        {
            IWaveField waves = waveSet != null ? new WaveSampler(waveSet) : null;
            if (sea1Swells != null && sea1Swells.Field != null)
            {
                waves = new Sea1CombinedWaves(waves, sea1Swells.Field, sea1Swells.AmplitudeAt);
            }
            ICurrentField current = lane.enabled ? lane.Create() : null;
            return new WaterQuery(waves, new ConstantWaterLevel(levelY), current);
        }

        /// <summary>Build the query and register it in the anchor (OnEnable; public as a test seam).</summary>
        public void Register()
        {
            query = BuildQuery();
            if (anchor != null)
            {
                anchor.Set(query, this);
            }
        }

        /// <summary>Clear the anchor if this source owns it (OnDisable; public as a test seam).</summary>
        public void Unregister()
        {
            if (anchor != null)
            {
                anchor.Clear(this);
            }
            query = null;
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            Unregister();
        }
    }
}
