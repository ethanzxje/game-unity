using MyVrGame.Core.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.Water
{
    /// <summary>
    /// Floating flow markers on the current lane (07-comfort.md: the current must be readable from afar, and a flat
    /// surface texture foreshortens ~20:1 at eye height, so the cue is upright): up to <see cref="MaxLeaves"/> leaves
    /// (two colours, Medium and High tiers) and <see cref="MaxFlecks"/> foam flecks (every tier). The shader turns each
    /// instance into a cylindrical billboard standing on the surface. Markers advect with the <see cref="CurrentField"/>,
    /// bob with the <see cref="WaveSampler"/> height, and respawn at the lane entry. One instanced draw per group,
    /// preallocated arrays, 0 B GC per frame.
    /// </summary>
    public sealed class WaterLeaves : MonoBehaviour
    {
        public const int MaxLeaves = 40;
        public const int MaxFlecks = 40;

        [SerializeField] private CurrentLaneSettings lane;
        [SerializeField] private float levelY;
        [SerializeField] private WaveSet waveSet;
        [SerializeField] private Mesh mesh;
        [SerializeField] private Material leafMoss;
        [SerializeField] private Material leafWood;
        [SerializeField] private Material fleck;
        [SerializeField] [Range(0, MaxLeaves)] private int leafCount = 40;
        [SerializeField] [Range(0, MaxFlecks)] private int fleckCount = 40;
        [SerializeField] private Vector2 leafSize = new Vector2(0.4f, 0.55f);
        [SerializeField] private Vector2 fleckSize = new Vector2(0.55f, 0.3f);
        [SerializeField] private int seed = 7;

        private CurrentField field;
        private WaveSampler sampler;
        private Vector2[] leafPos;
        private Vector2[] fleckPos;
        private Matrix4x4[] mossMatrices;
        private Matrix4x4[] woodMatrices;
        private Matrix4x4[] fleckMatrices;
        private int activeLeaves;
        private int activeFlecks;
        private bool leavesAllowed = true;
        private int respawns;

        public int ActiveCount => activeLeaves;
        public int ActiveFlecks => activeFlecks;
        public Vector2 PositionOf(int i) => leafPos[i];
        public Vector2 FleckPositionOf(int i) => fleckPos[i];

        /// <summary>Test and builder seam: set the lane, level and counts without a scene.</summary>
        public void Configure(CurrentLaneSettings laneSettings, float level, int leaves, int flecks)
        {
            lane = laneSettings;
            levelY = level;
            leafCount = Mathf.Clamp(leaves, 0, MaxLeaves);
            fleckCount = Mathf.Clamp(flecks, 0, MaxFlecks);
            Init();
        }

        /// <summary>Medium and High show leaves; Low keeps only the foam flecks (the minimum current cue of every tier).</summary>
        public void ApplyTier(QualityTier tier)
        {
            leavesAllowed = tier == QualityTier.Medium || tier == QualityTier.High;
            activeLeaves = leavesAllowed ? leafCount : 0;
            activeFlecks = fleckCount;
        }

        /// <summary>Advance all markers by dt seconds with the current field (pure; used by Render and tests).</summary>
        public void Step(float dt)
        {
            Advance(leafPos, activeLeaves, dt, 0);
            Advance(fleckPos, activeFlecks, dt, 101);
        }

        private void Advance(Vector2[] pos, int n, float dt, int salt)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 p = pos[i];
                Vector2 v = field.VelocityAt(p.x, p.y);
                p.x += v.x * dt;
                p.y += v.y * dt;
                if (p.x > lane.xMax - 1f || v.x < 0.02f)
                {
                    respawns++;
                    p = new Vector2(lane.xMin + 6f, lane.laneZ + (Hash(i + salt + respawns, 5) * 2f - 1f) * lane.coreHalfWidth);
                }
                pos[i] = p;
            }
        }

        /// <summary>Move by dt and submit the instanced draws for water time <paramref name="waterSeconds"/> (Update; also called by the capture helper).</summary>
        public void Render(float dt, float waterSeconds)
        {
            if (field == null)
            {
                Init(); // edit-mode capture: OnEnable has not run
            }
            if (field == null || mesh == null)
            {
                return;
            }
            Step(dt);
            for (int i = 0; i < activeLeaves; i++)
            {
                Matrix4x4 m = Place(leafPos[i], leafSize, waterSeconds);
                if ((i & 1) == 0)
                {
                    mossMatrices[i >> 1] = m;
                }
                else
                {
                    woodMatrices[i >> 1] = m;
                }
            }
            for (int i = 0; i < activeFlecks; i++)
            {
                fleckMatrices[i] = Place(fleckPos[i], fleckSize, waterSeconds);
            }
            Draw(leafMoss, mossMatrices, (activeLeaves + 1) >> 1);
            Draw(leafWood, woodMatrices, activeLeaves >> 1);
            Draw(fleck, fleckMatrices, activeFlecks);
        }

        private Matrix4x4 Place(Vector2 p, Vector2 size, float waterSeconds)
        {
            float h = 0f;
            if (sampler != null)
            {
                sampler.Sample(p.x, p.y, waterSeconds, out WaveSample s);
                h = s.Height;
            }
            // The quad's centre is its pivot: the marker stands with its lower edge a little under the surface.
            return Matrix4x4.TRS(new Vector3(p.x, levelY + h - 0.04f, p.y), Quaternion.identity, new Vector3(size.x, size.y, 1f));
        }

        private void Draw(Material material, Matrix4x4[] matrices, int n)
        {
            if (n > 0 && material != null)
            {
                Graphics.DrawMeshInstanced(mesh, 0, material, matrices, n, null, ShadowCastingMode.Off, false);
            }
        }

        private void OnEnable()
        {
            Init();
        }

        private void Init()
        {
            if (!lane.enabled)
            {
                activeLeaves = 0;
                activeFlecks = 0;
                field = null;
                return;
            }
            field = lane.Create();
            sampler = waveSet != null ? new WaveSampler(waveSet) : null;
            leafPos = new Vector2[MaxLeaves];
            fleckPos = new Vector2[MaxFlecks];
            mossMatrices = new Matrix4x4[(MaxLeaves + 1) >> 1];
            woodMatrices = new Matrix4x4[MaxLeaves >> 1];
            fleckMatrices = new Matrix4x4[MaxFlecks];
            SpreadAlongLane(leafPos, 0);
            SpreadAlongLane(fleckPos, 53);
            activeLeaves = leavesAllowed ? leafCount : 0;
            activeFlecks = fleckCount;
        }

        private void SpreadAlongLane(Vector2[] pos, int salt)
        {
            for (int i = 0; i < pos.Length; i++)
            {
                // Spread over the lane length, jittered across the core, so the first frame already shows markers everywhere.
                float u = (i + Hash(i + salt, 3)) / pos.Length;
                float x = Mathf.Lerp(lane.xMin + 6f, lane.xMax - 6f, u);
                pos[i] = new Vector2(x, lane.laneZ + (Hash(i + salt, 5) * 2f - 1f) * lane.coreHalfWidth);
            }
        }

        private float Hash(int i, int salt)
        {
            float s = Mathf.Sin((i + 1) * 12.9898f + salt * 78.233f + seed) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        private void Update()
        {
            Render(Time.deltaTime, WaterTime.Wrap(Time.timeAsDouble));
        }
    }
}
