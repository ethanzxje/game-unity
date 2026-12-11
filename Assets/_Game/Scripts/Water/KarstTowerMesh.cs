using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>One placeholder karst tower: world position of its base centre (x, z), base radius and height, m.</summary>
    [Serializable]
    public struct KarstTowerSpec
    {
        public Vector2 position;
        public float baseRadius;
        public float height;
        public int seed;

        public KarstTowerSpec(float x, float z, float baseRadius, float height, int seed)
        {
            position = new Vector2(x, z);
            this.baseRadius = baseRadius;
            this.height = height;
            this.seed = seed;
        }
    }

    /// <summary>
    /// Placeholder limestone towers around the lagoon, so the water has cliffs to reflect (world cubemap, decision log
    /// 2026-12-12). A lathe: <see cref="Rings"/> rings of <see cref="Segments"/> vertices (+1 seam column) whose radius
    /// follows a karst profile (waterline notch, bulging flanks, rounded top) plus periodic angular noise and flutes,
    /// closed by a cap fan. Plain C#, deterministic per seed; the builder turns the arrays into a Mesh. Stays in the
    /// Water module because the tests assembly can reach it there (like <see cref="LaneDressing"/>).
    /// </summary>
    public static class KarstTowerMesh
    {
        public const int Segments = 20;
        public const int Rings = 22;

        /// <summary>Depth of the tower base below the water level, m (hidden by the water and the bank).</summary>
        public const float BaseDepth = 3f;

        /// <summary>Largest radius relative to the base radius (profile bulge + noise), used for footprint checks.</summary>
        public const float MaxRadiusFactor = 1.4f;

        public static int VertexCount => Rings * (Segments + 1) + 1;
        public static int TriangleCount => (Rings - 1) * Segments * 2 + Segments;

        /// <summary>
        /// The RowingPool towers: 65-260 m from the lagoon centre, all outside the 100 m lagoon square and its bank
        /// (|x| or |z| > 53 m + the largest radius), so outside the rowing area and the current lane; none on the line
        /// from the lagoon towards the low western sun (V4 keeps its glint).
        /// </summary>
        public static readonly KarstTowerSpec[] RowingPoolTowers =
        {
            new KarstTowerSpec(-90f, 70f, 14f, 55f, 101),
            new KarstTowerSpec(-130f, -90f, 20f, 80f, 102),
            new KarstTowerSpec(-80f, -100f, 12f, 40f, 103),
            new KarstTowerSpec(20f, 130f, 18f, 70f, 104),
            new KarstTowerSpec(95f, 85f, 15f, 60f, 105),
            new KarstTowerSpec(150f, -40f, 22f, 90f, 106),
            new KarstTowerSpec(80f, -110f, 13f, 45f, 107),
            new KarstTowerSpec(-30f, -160f, 18f, 65f, 108),
            new KarstTowerSpec(-200f, 120f, 25f, 95f, 109),
            new KarstTowerSpec(210f, 150f, 24f, 85f, 110),
        };

        /// <summary>Build one tower in local space (origin = base centre at the water level, Y up).</summary>
        public static void Generate(KarstTowerSpec spec, out Vector3[] vertices, out Vector3[] normals, out Vector2[] uvs, out int[] triangles)
        {
            var rng = new System.Random(spec.seed);
            // Periodic angular noise: integer harmonics, so the seam closes exactly.
            const int harmonics = 4;
            var hAmp = new float[harmonics];
            var hPhase = new float[harmonics];
            for (int h = 0; h < harmonics; h++)
            {
                hAmp[h] = (float)(0.10 / (h + 1) * (0.5 + rng.NextDouble()));
                hPhase[h] = (float)(rng.NextDouble() * Math.PI * 2.0);
            }
            int flutes = 7 + rng.Next(5);
            float flutePhase = (float)(rng.NextDouble() * Math.PI * 2.0);
            float bulgeAt = 0.45f + 0.2f * (float)rng.NextDouble();
            Vector2 lean = new Vector2((float)(rng.NextDouble() - 0.5), (float)(rng.NextDouble() - 0.5)) * (0.15f * spec.baseRadius);

            int cols = Segments + 1;
            vertices = new Vector3[VertexCount];
            uvs = new Vector2[VertexCount];
            float total = spec.height + BaseDepth;
            for (int r = 0; r < Rings; r++)
            {
                float v = r / (float)(Rings - 1);
                float y = -BaseDepth + v * total;
                float above = Mathf.Clamp01(y / spec.height);
                float profile = Profile(above, bulgeAt);
                for (int s = 0; s < cols; s++)
                {
                    float a = (s % Segments) / (float)Segments * Mathf.PI * 2f;
                    float noise = 0f;
                    for (int h = 0; h < harmonics; h++)
                    {
                        noise += hAmp[h] * Mathf.Sin((h + 2) * a + hPhase[h] + v * (h + 1));
                    }
                    float flute = 0.05f * Mathf.Sin(flutes * a + flutePhase);
                    float radius = spec.baseRadius * Mathf.Min(profile * (1f + noise + flute), MaxRadiusFactor);
                    Vector2 offset = lean * (above * above);
                    vertices[r * cols + s] = new Vector3(Mathf.Cos(a) * radius + offset.x, y, Mathf.Sin(a) * radius + offset.y);
                    uvs[r * cols + s] = new Vector2(s / (float)Segments, above);
                }
            }
            int top = VertexCount - 1;
            Vector2 topOffset = lean;
            vertices[top] = new Vector3(topOffset.x, spec.height + 0.04f * spec.baseRadius, topOffset.y);
            uvs[top] = new Vector2(0.5f, 1f);

            triangles = new int[TriangleCount * 3];
            int t = 0;
            for (int r = 0; r + 1 < Rings; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int a = r * cols + s;
                    int b = a + 1;
                    int c = a + cols;
                    int d = c + 1;
                    // Outward-facing (clockwise seen from outside, Unity front face).
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }
            int last = (Rings - 1) * cols;
            for (int s = 0; s < Segments; s++)
            {
                triangles[t++] = last + s;
                triangles[t++] = top;
                triangles[t++] = last + s + 1;
            }
            normals = ComputeNormals(vertices);
        }

        /// <summary>Radius factor along the height (0 = waterline, 1 = top): notch, bulge, rounded shoulder.</summary>
        public static float Profile(float above, float bulgeAt)
        {
            float notch = 1f - 0.18f * Mathf.Exp(-above * above / 0.0016f); // undercut at the waterline (~2-4 m)
            float bulge = 1f + 0.12f * Mathf.Exp(-(above - bulgeAt) * (above - bulgeAt) / 0.04f);
            float shoulder = Mathf.Sqrt(Mathf.Max(1f - Mathf.Pow(Mathf.Clamp01((above - 0.7f) / 0.3f), 2f), 0.02f));
            return notch * bulge * shoulder;
        }

        /// <summary>Smooth normals over the ring grid; the seam column wraps so it does not show.</summary>
        private static Vector3[] ComputeNormals(Vector3[] v)
        {
            int cols = Segments + 1;
            var n = new Vector3[v.Length];
            for (int r = 0; r < Rings; r++)
            {
                // Ring centre (the tower leans, so the axis is not at the origin near the top).
                Vector3 centre = Vector3.zero;
                for (int s = 0; s < Segments; s++)
                {
                    centre += v[r * cols + s];
                }
                centre /= Segments;
                for (int s = 0; s < cols; s++)
                {
                    int sw = s % Segments;
                    Vector3 left = v[r * cols + (sw + Segments - 1) % Segments];
                    Vector3 right = v[r * cols + (sw + 1) % Segments];
                    Vector3 down = v[Mathf.Max(r - 1, 0) * cols + sw];
                    Vector3 up = v[Mathf.Min(r + 1, Rings - 1) * cols + sw];
                    Vector3 nn = Vector3.Cross(up - down, right - left);
                    // Outward: away from the ring centre.
                    Vector3 radial = v[r * cols + sw] - centre;
                    radial.y = 0f;
                    if (Vector3.Dot(nn, radial) < 0f)
                    {
                        nn = -nn;
                    }
                    n[r * cols + s] = nn.sqrMagnitude > 1e-12f ? nn.normalized : Vector3.up;
                }
            }
            n[v.Length - 1] = Vector3.up;
            return n;
        }
    }
}
