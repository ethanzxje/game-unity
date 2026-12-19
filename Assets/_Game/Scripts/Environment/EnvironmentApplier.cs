using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Environment
{
    /// <summary>
    /// The only runtime code that writes the sky, the sun light and the scene's lighting settings (vr-environment rule).
    /// One per content scene. Most apply once. The gallery blends into night through <see cref="SetBlend"/>.
    /// RenderSettings belong to the ACTIVE scene: values are written only while this scene is active, and again when it
    /// becomes active (GameFlow activates a content scene after its objects woke up). The sky is drawn with a runtime
    /// copy of the template material, so Play mode never changes the M_Sky asset. 0 B per frame; no work per frame
    /// unless a preset / blend changed or the lighting settings still wait for this scene to become active.
    /// </summary>
    public sealed class EnvironmentApplier : MonoBehaviour
    {
        [SerializeField] private TimeOfDayPreset preset;
        [SerializeField] private Light sun;
        [Tooltip("M_Sky: copied at runtime, never written in Play mode.")]
        [SerializeField] private Material skyTemplate;
        [Tooltip("Optional: star dome + moon disc of the night looks (shown / hidden and placed per preset).")]
        [SerializeField] private NightSky nightSky;
        [Tooltip("Sea1's world frame when its coast is viewed from the gallery.")]
        [SerializeField] private Transform coastFrame;
        private static readonly int WorldToCoast = Shader.PropertyToID("_WorldToCoast");

        private Material skyInstance;
        private TimeOfDayPreset blendFrom;
        private TimeOfDayPreset blendTo;
        private float blendT;
        private bool valuesDirty = true;
        private bool settingsPending = true;
        private EnvironmentState current;

        /// <summary>The scene's preset.</summary>
        public TimeOfDayPreset Preset => preset;

        /// <summary>The values applied last (blended when a blend is set).</summary>
        public ref readonly EnvironmentState Current => ref current;

        /// <summary>The sky material in use. In Play mode always a runtime copy (made on first use), so Play mode never
        /// writes the template asset, whatever order Awake and <see cref="Configure"/> ran in.</summary>
        public Material Sky
        {
            get
            {
                if (!Application.isPlaying || skyTemplate == null)
                {
                    return skyTemplate;
                }
                if (skyInstance == null)
                {
                    skyInstance = new Material(skyTemplate) { name = skyTemplate.name + " (runtime)" };
                }
                return skyInstance;
            }
        }

        /// <summary>Builder seam: wire the applier.</summary>
        public void Configure(TimeOfDayPreset scenePreset, Light sunLight, Material sky)
        {
            preset = scenePreset;
            sun = sunLight;
            if (sky != skyTemplate)
            {
                DestroyInstance();
                skyTemplate = sky;
            }
            MarkDirty();
        }

        /// <summary>Builder seam: the scene's night sky props (may be null).</summary>
        public void SetNightSky(NightSky value)
        {
            nightSky = value;
            MarkDirty();
        }

        /// <summary>Use another preset (applied on the next frame, or now with <see cref="ApplyNow"/>).</summary>
        public void SetPreset(TimeOfDayPreset value)
        {
            preset = value;
            blendFrom = null;
            blendTo = null;
            MarkDirty();
        }

        /// <summary>
        /// Live blend from <paramref name="from"/> to <paramref name="to"/> at <paramref name="t"/> (0..1). The
        /// environment reflection switches at t = 0.5 (a cubemap swap, no re-bake).
        /// </summary>
        public void SetBlend(TimeOfDayPreset from, TimeOfDayPreset to, float t)
        {
            blendFrom = from;
            blendTo = to;
            blendT = Mathf.Clamp01(t);
            MarkDirty();
        }

        private void MarkDirty()
        {
            valuesDirty = true;
            settingsPending = true;
        }

        private void DestroyInstance()
        {
            if (skyInstance != null)
            {
                Destroy(skyInstance);
                skyInstance = null;
            }
        }

        // Unity leaves the interpolation mesh stale when probe data arrives or leaves additively.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterProbeUpdates()
        {
            LightProbes.needsRetetrahedralization -= LightProbes.Tetrahedralize;
            LightProbes.needsRetetrahedralization += LightProbes.Tetrahedralize;
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            MarkDirty();
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            if (coastFrame != null && gameObject.scene == SceneManager.GetActiveScene())
                Shader.SetGlobalMatrix(WorldToCoast, Matrix4x4.zero);
        }

        private void OnDestroy()
        {
            DestroyInstance();
        }

        private void OnActiveSceneChanged(Scene previous, Scene next)
        {
            if (next == gameObject.scene)
            {
                // The first additive scene can have data but no prior cells to invalidate.
                var probes = LightmapSettings.lightProbes;
                if (probes != null && probes.countSelf > 0 && probes.cellCountSelf == 0)
                {
                    LightProbes.Tetrahedralize();
                }
                settingsPending = true;
            }
        }

        private void LateUpdate()
        {
            // Nothing to do on most frames: values change only on a preset / blend change, and the lighting settings
            // wait (one cheap check per frame) until this scene is the active one.
            if (valuesDirty || (settingsPending && gameObject.scene == SceneManager.GetActiveScene()))
            {
                ApplyNow();
            }
        }

        /// <summary>
        /// Write the preset (or blend) now. The sky material and the sun are always written; the RenderSettings only
        /// while this scene is the active one (otherwise the next activation writes them). Returns whether the
        /// RenderSettings were written.
        /// </summary>
        public bool ApplyNow()
        {
            if (!Resolve(out current, out Cubemap reflection, out Cubemap cloudSky))
            {
                return false;
            }
            Material sky = Sky;
            if (sky != null)
            {
                EnvironmentWriter.WriteSky(sky, current, cloudSky);
            }
            if (nightSky != null)
            {
                nightSky.Apply(current);
            }
            if (sun != null)
            {
                EnvironmentWriter.WriteSun(sun, current);
            }
            valuesDirty = false;
            if (gameObject.scene != SceneManager.GetActiveScene())
            {
                return false;
            }
            Shader.SetGlobalMatrix(WorldToCoast, coastFrame != null ? coastFrame.worldToLocalMatrix : Matrix4x4.zero);
            EnvironmentWriter.WriteRenderSettings(current, sky, sun, reflection);
            if (blendFrom != null && blendTo != null && blendFrom.Reflection != blendTo.Reflection)
            {
                // Exchange the offline cubes at zero strength, without rendering a live probe on Quest.
                RenderSettings.reflectionIntensity = Mathf.SmoothStep(0f, 1f, Mathf.Abs(2f * blendT - 1f));
            }
            settingsPending = false;
            return true;
        }

        private bool Resolve(out EnvironmentState state, out Cubemap reflection, out Cubemap cloudSky)
        {
            if (blendFrom != null && blendTo != null)
            {
                state = EnvironmentState.Lerp(blendFrom.Values, blendTo.Values, blendT);
                if (coastFrame != null)
                {
                    // Keep the gallery's cloud mask in the same world frame and reveal stars as daylight recedes.
                    state.CloudYaw = blendFrom.Values.CloudYaw;
                    state.Stars = Mathf.Lerp(blendFrom.Values.Stars, blendTo.Values.Stars, blendT * blendT);
                }
                // The cubemaps switch at the middle, like the cloud kind in the blended values.
                TimeOfDayPreset half = blendT < 0.5f ? blendFrom : blendTo;
                reflection = half.Reflection;
                cloudSky = half.CloudSky;
                return true;
            }
            if (preset != null)
            {
                state = preset.Values;
                reflection = preset.Reflection;
                cloudSky = preset.CloudSky;
                return true;
            }
            state = default;
            reflection = null;
            cloudSky = null;
            return false;
        }
    }
}
