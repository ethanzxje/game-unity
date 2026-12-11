using UnityEngine;
using Unity.Profiling;

namespace MyVrGame.Water
{
    /// <summary>
    /// Draws the scene's <see cref="RippleField"/> as one dynamic mesh of world-space quads lying on the water surface
    /// (one draw call, MyVrGame/WaterRipple). Registers the field in the <see cref="RippleAnchor"/> so the paddle, the
    /// wake and props can spawn ripples. Capacity = the tier's ripple budget (09-performance.md: 24 / 64 / 96). No
    /// allocation per frame: vertex arrays are built once; dead ripples collapse to a point.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class WaterRipples : MonoBehaviour
    {
        private static readonly ProfilerMarker Marker = new ProfilerMarker("Water.Ripples");

        [SerializeField] private RippleAnchor rippleAnchor;
        [SerializeField] private WaterAnchor waterAnchor;
        [Tooltip("Max live ripples (tier budget, 09-performance.md; Medium 64).")]
        [SerializeField] private int capacity = 64;
        [Tooltip("Height above the wave surface, m (avoids z-fighting with the water).")]
        [SerializeField] private float lift = 0.01f;

        private RippleField field;
        private bool uploadedEmpty;
        private Mesh mesh;
        private Vector3[] vertices;
        private Vector2[] life;

        public RippleField Field => field;

        public int Capacity => capacity;

        private void Awake()
        {
            Build();
        }

        /// <summary>Create the field and the mesh (Awake; public as a test seam / for a tier change).</summary>
        public void Build()
        {
            field = new RippleField(capacity);
            int n = field.Capacity;
            vertices = new Vector3[n * 4];
            life = new Vector2[n * 4];
            var uv = new Vector2[n * 4];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int v = i * 4;
                uv[v] = new Vector2(-1f, -1f);
                uv[v + 1] = new Vector2(1f, -1f);
                uv[v + 2] = new Vector2(1f, 1f);
                uv[v + 3] = new Vector2(-1f, 1f);
                int t = i * 6;
                tris[t] = v;
                tris[t + 1] = v + 2;
                tris[t + 2] = v + 1;
                tris[t + 3] = v;
                tris[t + 4] = v + 3;
                tris[t + 5] = v + 2;
            }
            if (mesh == null)
            {
                mesh = new Mesh { name = "WaterRipples" };
                mesh.MarkDynamic();
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.uv2 = life;
            mesh.SetTriangles(tris, 0);
            // Ripples can appear anywhere on the lagoon: never frustum-cull the whole batch by stale bounds.
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(10000f, 100f, 10000f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void OnEnable()
        {
            // Quads are built in world space: this transform must stay at the origin, unscaled.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            if (field == null)
            {
                Build();
            }
            if (rippleAnchor != null)
            {
                rippleAnchor.Set(field, this);
            }
        }

        private void OnDisable()
        {
            if (rippleAnchor != null)
            {
                rippleAnchor.Clear(this);
            }
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }

        private void LateUpdate()
        {
            using (Marker.Auto())
            {
                float now = Time.time;
                field.Tick(now);
                if (field.LiveCount == 0)
                {
                    if (uploadedEmpty)
                    {
                        return; // nothing changed since the last empty upload
                    }
                    uploadedEmpty = true;
                }
                else
                {
                    uploadedEmpty = false;
                }
                WaterQuery water = waterAnchor != null ? waterAnchor.Query : null;
                float waterTime = WaterTime.Wrap(Time.timeAsDouble);
                // The mesh lives in world space: keep this transform at the origin (the builder places it there).
                for (int i = 0; i < field.Capacity; i++)
                {
                    int v = i * 4;
                    if (!field.IsAlive(i))
                    {
                        vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = Vector3.zero;
                        life[v] = life[v + 1] = life[v + 2] = life[v + 3] = new Vector2(1f, 0f);
                        continue;
                    }
                    Vector2 c = field.Center(i);
                    float y = 0f;
                    if (water != null)
                    {
                        water.Sample(c.x, c.y, waterTime, out WaterPoint p);
                        y = p.SurfaceY;
                    }
                    y += lift;
                    float r = field.Radius(i, now);
                    vertices[v] = new Vector3(c.x - r, y, c.y - r);
                    vertices[v + 1] = new Vector3(c.x + r, y, c.y - r);
                    vertices[v + 2] = new Vector3(c.x + r, y, c.y + r);
                    vertices[v + 3] = new Vector3(c.x - r, y, c.y + r);
                    Vector2 l = new Vector2(field.Age01(i, now), field.Strength(i));
                    life[v] = life[v + 1] = life[v + 2] = life[v + 3] = l;
                }
                mesh.SetVertices(vertices);
                mesh.SetUVs(1, life);
            }
        }
    }
}
