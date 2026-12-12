using UnityEngine;

namespace MyVrGame.Environment
{
    /// <summary>
    /// One time-of-day look (04-art-direction.md "Mood per time of day": Dawn, Morning, Afternoon, Dusk/Night). Values
    /// are written by <c>TimeOfDayBuilder</c>; the sky-only reflection cubemap is baked from these values per preset
    /// (the water reflects it). Applied by <see cref="EnvironmentApplier"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Environment/Time Of Day Preset", fileName = "TOD_")]
    public sealed class TimeOfDayPreset : ScriptableObject
    {
        [SerializeField] private EnvironmentState values;
        [Tooltip("Sky-only environment reflection baked from this preset (128², LDR). The water's sky reflection.")]
        [SerializeField] private Cubemap reflection;
        [Tooltip("HDRI cloud sky of a preset with photo clouds (RowingGame's looks: one Stylized Skyboxes sky per look). None = the sky material keeps its own.")]
        [SerializeField] private Cubemap cloudSky;

        /// <summary>The preset's values.</summary>
        public ref readonly EnvironmentState Values => ref values;

        /// <summary>Baked sky reflection, or null when not baked yet.</summary>
        public Cubemap Reflection => reflection;

        /// <summary>HDRI of the photo cloud layer, or null (relit-mask presets).</summary>
        public Cubemap CloudSky => cloudSky;

        /// <summary>Builder / test seam: replace the values.</summary>
        public void SetValues(in EnvironmentState state)
        {
            values = state;
        }

        /// <summary>Builder seam: set the baked reflection.</summary>
        public void SetReflection(Cubemap cube)
        {
            reflection = cube;
        }

        /// <summary>Builder / test seam: set the HDRI of the photo cloud layer.</summary>
        public void SetCloudSky(Cubemap cube)
        {
            cloudSky = cube;
        }
    }
}
