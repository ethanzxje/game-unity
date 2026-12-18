using MyVrGame.Core.Events;
using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Core.Comfort
{
    /// <summary>
    /// Eye-locked comfort vignette (07-comfort.md): a ring mesh whose shader (<c>MyVrGame/ComfortVignette</c>) places
    /// it in each eye's view space, clear inside the clear angle, fading to black at the dark angle. Driven by a motion
    /// share 0..1 from the boat or walking body, hidden (no GPU cost) at 0.
    /// Lives under the eye camera in the XR rig.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ComfortVignette : MonoBehaviour
    {
        /// <summary>Segments around the ring.</summary>
        public const int Segments = 48;

        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int ClearId = Shader.PropertyToID("_ClearDegrees");
        private static readonly int DarkId = Shader.PropertyToID("_DarkDegrees");

        [Tooltip("Motion share 0..1 (speed / full walk speed) from the walking body.")]
        [SerializeField] private FloatEventChannel motionChanged;
        [Tooltip("On-foot vignette setting (07-comfort.md: Low by default).")]
        [SerializeField] private VignetteLevel level = VignetteLevel.Low;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Mesh mesh;
        private float strength;
        private float walkShare;
        private float boatShare;

        /// <summary>Current strength 0..1 (tests).</summary>
        public float Strength => strength;

        /// <summary>True while the ring draws.</summary>
        public bool Visible => meshRenderer != null && meshRenderer.enabled;

        /// <summary>The on-foot vignette level (settings).</summary>
        public VignetteLevel Level
        {
            get => level;
            set
            {
                level = value;
                if (boatShare == 0f) Apply(walkShare, level);
            }
        }

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            mesh = BuildRing();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            Apply(0f, level);
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }

        private void OnEnable()
        {
            if (motionChanged != null)
            {
                motionChanged.Raised += OnMotion;
            }
        }

        private void OnDisable()
        {
            if (motionChanged != null)
            {
                motionChanged.Raised -= OnMotion;
            }
            walkShare = boatShare = 0f;
            Apply(0f, level);
        }

        private void OnMotion(float share)
        {
            walkShare = share;
            if (boatShare == 0f) Apply(share, level);
        }

        public void SetBoatMotion(float share, VignetteLevel boatLevel)
        {
            float next = VignetteMath.Strength(share, boatLevel);
            if (next == 0f && boatShare == 0f) return;
            boatShare = next;
            if (boatShare > 0f) Apply(boatShare, boatLevel);
            else Apply(walkShare, level);
        }

        private void Apply(float value, VignetteLevel activeLevel)
        {
            strength = VignetteMath.Strength(value, activeLevel);
            if (meshRenderer == null)
            {
                return;
            }
            VignetteMath.Angles(activeLevel, out float clear, out float dark);
            block.SetFloat(StrengthId, strength);
            block.SetFloat(ClearId, clear);
            block.SetFloat(DarkId, dark);
            meshRenderer.SetPropertyBlock(block);
            meshRenderer.enabled = strength > 0.001f;
        }

        /// <summary>
        /// Three rings of <see cref="Segments"/> vertices: position.xy = direction around the view axis, uv.x = ring
        /// (0 clear edge, 1 dark edge, 2 outside the field of view). The shader turns them into view-space points.
        /// </summary>
        private static Mesh BuildRing()
        {
            var vertices = new Vector3[Segments * 3];
            var uvs = new Vector2[Segments * 3];
            for (int ring = 0; ring < 3; ring++)
            {
                for (int i = 0; i < Segments; i++)
                {
                    float a = i * Mathf.PI * 2f / Segments;
                    vertices[ring * Segments + i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    uvs[ring * Segments + i] = new Vector2(ring, 0f);
                }
            }
            var triangles = new int[Segments * 2 * 2 * 3];
            int t = 0;
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < Segments; i++)
                {
                    int a0 = ring * Segments + i;
                    int a1 = ring * Segments + (i + 1) % Segments;
                    int b0 = a0 + Segments;
                    int b1 = a1 + Segments;
                    triangles[t++] = a0; triangles[t++] = b0; triangles[t++] = a1;
                    triangles[t++] = a1; triangles[t++] = b0; triangles[t++] = b1;
                }
            }
            var m = new Mesh { name = "ComfortVignetteRing" };
            m.vertices = vertices;
            m.uv = uvs;
            m.triangles = triangles;
            // The shader ignores the transform: big bounds so the ring is never frustum-culled.
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            return m;
        }
    }
}
