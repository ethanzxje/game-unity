using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Pushes the water state to the shader each frame (wave terms, wrapped water time, level, wave-fade centre) and
    /// keeps the radial mesh under the final seated camera pose. Sea1 uses a continuous centre: moving a radially
    /// sampled surface by a whole cell used to abruptly change which triangle represented the same world point.
    /// Other profiles keep their legacy centre. The mesh is generated once (Awake); rendering keeps the same clock
    /// as physics: <see cref="WaterTime.Wrap"/> of the engine time.
    /// </summary>
    [DefaultExecutionOrder(120)] // after RigFollower (100), before the surface-bound visual effects
    [RequireComponent(typeof(WaterSource))]
    public sealed class WaterSurfaceApplier : MonoBehaviour
    {
        /// <summary>Default wave fade distances from the camera, m.</summary>
        public const float DefaultFadeStart = 8f;
        public const float DefaultFadeEnd = 12f;

        [SerializeField] private MeshFilter surface;
        [SerializeField] private Sea1SwellDriver sea1Swell;
        [SerializeField] private WaterMeshSettings mesh = WaterMeshSettings.Default;
        [Tooltip("Waves fade out between these distances from the camera (m): the vertex spacing there (0.15 m to 10 m, then growing) must stay below half the shortest wavelength (0.7 m). The CPU sampler equals the shader only inside the start distance.")]
        [SerializeField] private float waveFadeStart = DefaultFadeStart;
        [SerializeField] private float waveFadeEnd = DefaultFadeEnd;

        private readonly WaterShaderParams shaderParams = new WaterShaderParams();
        private WaterSource source;
        private Transform cameraTransform;
        private Transform surfaceTransform;
        private float timeOverride = -1f;
        private bool hasCenter;
        private Vector3 centerOverride;
        private Mesh createdMesh;

        /// <summary>Wrapped water time used for rendering this frame, s.</summary>
        public float WaterNow => timeOverride >= 0f ? timeOverride : WaterTime.Wrap(Time.timeAsDouble);

        /// <summary>Freeze the water clock at <paramref name="seconds"/> (captures, tests); a negative value releases it.</summary>
        public void SetTimeOverride(float seconds)
        {
            timeOverride = seconds;
        }

        /// <summary>Centre the mesh on a fixed position instead of the camera (captures, tests).</summary>
        public void SetCenterOverride(Vector3 position)
        {
            hasCenter = true;
            centerOverride = position;
        }

        /// <summary>Follow the camera again after <see cref="SetCenterOverride"/>.</summary>
        public void ClearCenterOverride()
        {
            hasCenter = false;
        }

        /// <summary>Sea1 option: keep comparable triangle count but spend rings on true longer offshore waves.</summary>
        public void ConfigureSea1SwellMesh(Sea1SwellDriver driver)
        {
            ReleaseMesh();
            sea1Swell = driver;
            mesh = WaterMeshSettings.Default;
            mesh.innerRadius = 7f;
            mesh.innerSpacing = .148f;
            mesh.growthLength = 2.6f;
            mesh.swellMidRadius = 47f;
            mesh.swellMidSpacing = 1.21f;
            mesh.swellFarRadius = 86f;
            mesh.swellFarSpacing = 2.3f;
        }

        /// <summary>Create the mesh when the surface has none (Awake does this; the capture tool calls it in Edit mode).</summary>
        public void EnsureMesh()
        {
            if (surface != null && surface.sharedMesh == null)
            {
                createdMesh = WaterMeshGenerator.Create(mesh, !Application.isEditor);
                createdMesh.hideFlags = HideFlags.DontSave;
                surface.sharedMesh = createdMesh;
            }
        }

        /// <summary>Push all shader state and move the mesh now (also callable in Edit mode).</summary>
        public void Apply()
        {
            if (source == null)
            {
                source = GetComponent<WaterSource>();
            }
            if (surface != null && surfaceTransform == null)
            {
                surfaceTransform = surface.transform;
            }
            if (source.Waves != null)
            {
                shaderParams.PushWaves(source.Waves);
            }
            shaderParams.PushTime(WaterNow);
            shaderParams.PushLevel(source.LevelY);
            shaderParams.PushCurrent(source.HasCurrent);
            // The distant gallery has a fixed plane. Only the level and clock apply there.
            if (surface == null && sea1Swell == null && source.Waves == null) return;

            Vector3 c = Vector3.zero;
            if (hasCenter)
            {
                c = centerOverride;
            }
            else
            {
                if (cameraTransform == null)
                {
                    cameraTransform = FindCamera();
                }
                if (cameraTransform != null)
                {
                    c = cameraTransform.position;
                }
            }
            shaderParams.PushCenter(c.x, c.z, waveFadeStart, waveFadeEnd);
            if (sea1Swell != null)
            {
                sea1Swell.SetView(c);
            }
            if (surfaceTransform != null)
            {
                float step = mesh.innerSpacing;
                surfaceTransform.position = sea1Swell != null
                    ? new Vector3(c.x, source.LevelY, c.z)
                    : new Vector3(Mathf.Round(c.x / step) * step, source.LevelY, Mathf.Round(c.z / step) * step);
            }
        }

        private static Transform FindCamera()
        {
            Camera cam = Camera.main;
            return cam != null ? cam.transform : null;
        }

        private void Awake()
        {
            source = GetComponent<WaterSource>();
            if (surface != null)
            {
                surfaceTransform = surface.transform;
            }
            EnsureMesh();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void OnDestroy()
        {
            ReleaseMesh();
        }

        /// <summary>Destroy the mesh this component generated (Edit mode captures call it so the scene stays clean).</summary>
        public void ReleaseMesh()
        {
            if (createdMesh != null)
            {
                if (surface != null)
                {
                    surface.sharedMesh = null;
                }
                if (Application.isPlaying)
                {
                    Destroy(createdMesh);
                }
                else
                {
                    DestroyImmediate(createdMesh);
                }
                createdMesh = null;
            }
        }

        private void LateUpdate()
        {
            Apply();
        }
    }
}
