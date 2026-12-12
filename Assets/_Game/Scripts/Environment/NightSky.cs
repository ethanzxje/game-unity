using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.Environment
{
    /// <summary>
    /// RowingGame's night sky props (its regions 6-7): a star dome and a moon disc, unlit and never fogged
    /// (<c>MyVrGame/SkyProp</c>). <see cref="EnvironmentApplier"/> shows / hides them per preset and puts the moon where
    /// the night's light comes from. They are centered on each camera by POSITION only, just before it renders: they
    /// never turn with the boat or the head, so the night sky stays fixed in the world (07-comfort: the world, not the
    /// sky, carries motion). The meshes were modelled 850-900 m out (RowingGame's far plane: 1000 m); this object is
    /// scaled by <see cref="Scale"/> so they sit inside this game's 600 m far plane - the same size on the retina.
    /// 0 B per frame; no work while both props are hidden (the component switches itself off).
    /// </summary>
    public sealed class NightSky : MonoBehaviour
    {
        /// <summary>Radius of the star dome mesh, meters (RowingGame <c>star_dome.py</c>).</summary>
        public const float DomeRadius = 900f;
        /// <summary>Distance of the moon disc from the viewer in the unscaled group, meters (RowingGame).</summary>
        public const float MoonDistance = 850f;
        /// <summary>Uniform scale of the group: 900 m × 0.6 = 540 m, inside the 600 m far plane.</summary>
        public const float Scale = 0.6f;

        [SerializeField] private GameObject starDome;
        [SerializeField] private Transform moonDisc;

        /// <summary>The star dome is shown (scripted checks).</summary>
        public bool StarDomeShown => starDome != null && starDome.activeSelf;

        /// <summary>The moon disc is shown (scripted checks).</summary>
        public bool MoonShown => moonDisc != null && moonDisc.gameObject.activeSelf;

        /// <summary>Builder / test seam: wire the props.</summary>
        public void Configure(GameObject dome, Transform moon)
        {
            starDome = dome;
            moonDisc = moon;
        }

        /// <summary>Local position of the moon disc for a light at this elevation / azimuth (unscaled group space).</summary>
        public static Vector3 MoonLocalPosition(float elevationDeg, float azimuthDeg)
        {
            return SunMath.TowardSun(elevationDeg, azimuthDeg) * MoonDistance;
        }

        /// <summary>Show / hide the props for <paramref name="s"/> and place the moon; allocation-free.</summary>
        public void Apply(in EnvironmentState s)
        {
            bool dome = s.ShowsStarDome;
            bool moon = s.ShowsMoonDisc;
            if (starDome != null && starDome.activeSelf != dome)
            {
                starDome.SetActive(dome);
            }
            if (moonDisc != null)
            {
                if (moonDisc.gameObject.activeSelf != moon)
                {
                    moonDisc.gameObject.SetActive(moon);
                }
                if (moon)
                {
                    // Far out where the night's light comes from, its front (+Z) facing the viewer.
                    Vector3 toward = SunMath.TowardSun(s.SunElevation, s.SunAzimuth);
                    moonDisc.localPosition = toward * MoonDistance;
                    moonDisc.localRotation = Quaternion.LookRotation(-toward, Vector3.up);
                }
            }
            bool any = dome || moon;
            if (enabled != any)
            {
                enabled = any;
            }
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            transform.position = cam.transform.position;
        }
    }
}
