using System.Collections.Generic;
using System.Text;
using MyVrGame.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Upright cues of the RowingPool current lane (04-art-direction.md "Water: Currents", review of V3): reed clumps on
    /// both lane edges (placement from <see cref="LaneDressing"/>), a float rope across the lane anchored on two edge
    /// posts and bowed downstream by the current, and an upstream post with white water (bow cushion + V wake).
    /// Chunky, soft low-poly shapes, all baked into ONE static mesh with the <c>MyVrGame/LaneDressing</c> shader
    /// (one draw call; vertex color A = sway weight). Called by <see cref="RowingPoolBuilder"/>. Idempotent.
    /// </summary>
    public static class LaneDressingBuilder
    {
        public const string MeshPath = WaterSurfaceBuilder.DataDir + "/LaneDressing.asset";
        public const string MaterialPath = WaterSurfaceBuilder.MaterialsDir + "/M_LaneDressing.mat";

        /// <summary>Float rope: crosses the lane at this x (upstream of V3's line of sight), anchors in still water.</summary>
        public const float RopeX = -7f;

        /// <summary>Upstream post with white water, in the lane core.</summary>
        public static readonly Vector2 PostXZ = new Vector2(-13f, RowingPoolLayout.CurrentLaneZ + 0.8f);

        private const int Seed = 7;

        // 04-art-direction.md palette (no pure white or black; amber is reserved for usable things).
        private static readonly Color Moss = new Color32(0x6F, 0x8F, 0x4F, 0xFF);
        private static readonly Color MossLight = new Color32(0xA4, 0xB0, 0x6A, 0xFF);
        private static readonly Color MossDark = new Color32(0x4E, 0x6B, 0x3A, 0xFF);
        private static readonly Color Wood = new Color32(0x7A, 0x5A, 0x3C, 0xFF);
        private static readonly Color Foam = new Color32(0xF4, 0xEE, 0xDF, 0xFF);
        private static readonly Color LimestoneShadow = new Color32(0x8E, 0x8A, 0x83, 0xFF);

        private static readonly List<Vector3> Verts = new List<Vector3>();
        private static readonly List<Vector3> Normals = new List<Vector3>();
        private static readonly List<Color> Colors = new List<Color>();
        private static readonly List<int> Tris = new List<int>();

        public static void Build(Transform parent, StringBuilder log)
        {
            Verts.Clear();
            Normals.Clear();
            Colors.Clear();
            Tris.Clear();

            CurrentLaneSettings lane = WaterSurfaceBuilder.Lane();
            CurrentField field = lane.Create();
            float level = RowingPoolLayout.WaterLevel;

            // Reeds.
            var clumps = new Vector2[LaneDressing.MaxClumps];
            int n = LaneDressing.ClumpPositions(lane, Seed, clumps);
            for (int i = 0; i < n; i++)
            {
                Vector2 c = clumps[i];
                float lean = LaneDressing.ReedLeanDegrees(field.VelocityAt(c.x, c.y).magnitude);
                AddClump(new Vector3(c.x, level - 0.1f, c.y), LaneDressing.ReedHeight(i, Seed), lean, i);
            }

            // Float rope across the lane, anchored on posts in still water, bowed downstream by the current.
            float zA = lane.laneZ - lane.coreHalfWidth - lane.rampWidth;
            float zB = lane.laneZ + lane.coreHalfWidth + lane.rampWidth;
            AddPost(new Vector3(RopeX, level, zA), 0.1f, 1.1f, Wood);
            AddPost(new Vector3(RopeX, level, zB), 0.1f, 1.1f, Wood);
            const int ropeSegs = 48;
            var rope = new Vector3[ropeSegs + 1];
            for (int k = 0; k <= ropeSegs; k++)
            {
                float z = Mathf.Lerp(zA, zB, k / (float)ropeSegs);
                rope[k] = new Vector3(RopeX + LaneDressing.RopeBow(field, lane, RopeX, z), level + 0.05f, z);
            }
            rope[0].y = rope[ropeSegs].y = level + 0.35f; // tied to the posts
            AddTube(rope, 0.035f, Wood);
            int floatIndex = 0;
            for (float z = zA + 0.9f; z < zB - 0.6f; z += 0.9f)
            {
                var p = new Vector3(RopeX + LaneDressing.RopeBow(field, lane, RopeX, z), level + 0.04f, z);
                Color floatCol = (floatIndex++ % 3 == 2) ? LimestoneShadow : Foam;
                AddEllipsoid(p, new Vector3(0.2f, 0.13f, 0.2f), floatCol, 0f, 8, 5);
            }

            // Upstream post with white water: bow cushion in front, a V wake and a centre streak downstream.
            Vector3 post = new Vector3(PostXZ.x, level, PostXZ.y);
            AddPost(post, 0.2f, 1.5f, Wood);
            AddEllipsoid(post + new Vector3(-0.22f, 0.03f, 0f), new Vector3(0.28f, 0.12f, 0.42f), Foam, 0.15f, 10, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < 7; k++)
                {
                    float t = k / 6f;
                    float along = 0.25f + t * 4.5f;
                    float across = side * (0.3f + along * Mathf.Tan(16f * Mathf.Deg2Rad));
                    float r = Mathf.Lerp(0.3f, 0.1f, t);
                    AddEllipsoid(post + new Vector3(along, 0.02f, across), new Vector3(r * 1.6f, r * 0.35f, r), Foam, 0.3f, 6, 3);
                }
            }
            for (int k = 0; k < 4; k++)
            {
                float along = 0.6f + k * 1.1f;
                float r = Mathf.Lerp(0.22f, 0.08f, k / 3f);
                AddEllipsoid(post + new Vector3(along, 0.01f, 0f), new Vector3(r * 2.5f, r * 0.3f, r), Foam, 0.3f, 6, 3);
            }

            Mesh mesh = SaveMesh();
            Material mat = DressingMaterial();

            var go = new GameObject("LaneDressing");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // Not static: the vertex sway must not be batched away; one renderer is one draw anyway.

            // The upstream post is solid (the boat bumps it); reeds and the floating rope are soft (no collider).
            var col = new GameObject("UpstreamPostCollider");
            col.transform.SetParent(go.transform, false);
            col.transform.position = post + new Vector3(0f, 0.25f, 0f);
            var cap = col.AddComponent<CapsuleCollider>();
            cap.radius = 0.2f;
            cap.height = 2.5f;
            col.isStatic = true;

            log.AppendLine($"lane dressing: {n} reed clumps, float rope at x {RopeX} (bow {LaneDressing.RopeMaxBow} m), " +
                           $"upstream post + white water; {mesh.vertexCount} verts, {mesh.GetIndexCount(0) / 3} tris, 1 draw");
        }

        private static void AddClump(Vector3 basePos, float height, float leanDeg, int index)
        {
            Vector3 flow = Vector3.right;
            float tanLean = Mathf.Tan(leanDeg * Mathf.Deg2Rad);
            const int blades = 9;
            for (int b = 0; b < blades; b++)
            {
                float yaw = (b / (float)blades + LaneDressing.Hash(index * 13 + b, 3) * 0.3f) * Mathf.PI * 2f;
                var spread = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                float h = height * Mathf.Lerp(0.55f, 1f, LaneDressing.Hash(index * 13 + b, 5));
                Vector3 root = basePos + spread * 0.08f;
                float tint = LaneDressing.Hash(index * 13 + b, 9);
                AddBlade(root, h, tanLean, spread * 0.18f, flow, 0.12f, Color.Lerp(MossDark, Moss, tint), Color.Lerp(Moss, MossLight, tint * 0.5f));
            }
            // Two cattail heads: chunky brown shapes near the top of the tallest stems.
            for (int c = 0; c < 2; c++)
            {
                float yaw = (c * 0.5f + LaneDressing.Hash(index, 21)) * Mathf.PI * 2f;
                var spread = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * 0.1f;
                float h = height * (c == 0 ? 1.0f : 0.85f);
                Vector3 a = StemPoint(basePos, h, tanLean, spread, flow, 0.78f);
                Vector3 e = StemPoint(basePos, h, tanLean, spread, flow, 0.95f);
                AddEllipsoid((a + e) * 0.5f, new Vector3(0.055f, (e - a).magnitude * 0.5f + 0.02f, 0.055f), Wood, 0.85f, 5, 3,
                    Quaternion.FromToRotation(Vector3.up, (e - a).normalized));
                AddTube(new[] { basePos, StemPoint(basePos, h, tanLean, spread, flow, 0.5f), a }, 0.015f, MossDark, 0.5f, 4);
            }
        }

        /// <summary>Point at fraction s of a stem: up, plus the lean (bending more toward the tip) and the clump spread.</summary>
        private static Vector3 StemPoint(Vector3 root, float h, float tanLean, Vector3 spread, Vector3 flow, float s)
        {
            return root + Vector3.up * (h * s) + flow * (h * tanLean * Mathf.Pow(s, 1.6f)) + spread * (h * s);
        }

        private static void AddBlade(Vector3 root, float h, float tanLean, Vector3 spread, Vector3 flow, float width, Color baseCol, Color tipCol)
        {
            const int segs = 4;
            Vector3 dirHoriz = spread.sqrMagnitude > 1e-6f ? spread.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dirHoriz).normalized;
            int start = Verts.Count;
            for (int k = 0; k <= segs; k++)
            {
                float s = k / (float)segs;
                Vector3 p = StemPoint(root, h, tanLean, spread, flow, s);
                Vector3 p2 = StemPoint(root, h, tanLean, spread, flow, Mathf.Min(s + 0.05f, 1f));
                Vector3 p1 = StemPoint(root, h, tanLean, spread, flow, Mathf.Max(s - 0.05f, 0f));
                Vector3 tangent = (p2 - p1).normalized;
                Vector3 normal = Vector3.Cross(side, tangent).normalized;
                // Tip blunt, not a needle: chunky silhouette that survives 25 m.
                float w = width * Mathf.Lerp(1f, 0.25f, s) * 0.5f;
                Color c = Color.Lerp(baseCol, tipCol, s);
                c.a = s;
                Vert(p - side * w, normal, c);
                Vert(p + side * w, normal, c);
            }
            for (int k = 0; k < segs; k++)
            {
                int a = start + k * 2;
                Quad(a, a + 1, a + 3, a + 2);
            }
        }

        private static void AddPost(Vector3 waterPoint, float radius, float heightAbove, Color color)
        {
            var path = new[] { waterPoint + Vector3.down * 0.6f, waterPoint + Vector3.up * heightAbove };
            AddTube(path, radius, color, 0f, 10);
            // Rounded top.
            AddEllipsoid(waterPoint + Vector3.up * heightAbove, new Vector3(radius, radius * 0.6f, radius), color, 0f, 10, 4);
        }

        private static void AddTube(Vector3[] path, float radius, Color color, float sway = 0f, int sides = 6)
        {
            int start = Verts.Count;
            for (int k = 0; k < path.Length; k++)
            {
                Vector3 t = (path[Mathf.Min(k + 1, path.Length - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
                Vector3 u = Mathf.Abs(Vector3.Dot(t, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
                Vector3 a = Vector3.Cross(t, u).normalized;
                Vector3 b = Vector3.Cross(a, t).normalized;
                Color c = color;
                c.a = sway * k / Mathf.Max(1, path.Length - 1);
                for (int s = 0; s < sides; s++)
                {
                    float ang = s / (float)sides * Mathf.PI * 2f;
                    Vector3 n = a * Mathf.Cos(ang) + b * Mathf.Sin(ang);
                    Vert(path[k] + n * radius, n, c);
                }
            }
            for (int k = 0; k + 1 < path.Length; k++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides;
                    Quad(start + k * sides + s, start + k * sides + s1, start + (k + 1) * sides + s1, start + (k + 1) * sides + s);
                }
            }
        }

        private static void AddEllipsoid(Vector3 c, Vector3 r, Color color, float sway, int segs, int rings)
        {
            AddEllipsoid(c, r, color, sway, segs, rings, Quaternion.identity);
        }

        private static void AddEllipsoid(Vector3 c, Vector3 r, Color color, float sway, int segs, int rings, Quaternion rot)
        {
            int start = Verts.Count;
            Color col = color;
            col.a = sway;
            for (int j = 0; j <= rings; j++)
            {
                float phi = Mathf.PI * j / rings; // 0 = top
                for (int i = 0; i <= segs; i++)
                {
                    float th = Mathf.PI * 2f * i / segs;
                    var unit = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    Vector3 p = new Vector3(unit.x * r.x, unit.y * r.y, unit.z * r.z);
                    Vector3 n = new Vector3(unit.x / r.x, unit.y / r.y, unit.z / r.z).normalized;
                    Vert(c + rot * p, rot * n, col);
                }
            }
            for (int j = 0; j < rings; j++)
            {
                for (int i = 0; i < segs; i++)
                {
                    int a = start + j * (segs + 1) + i;
                    int b = a + segs + 1;
                    Quad(a, a + 1, b + 1, b);
                }
            }
        }

        private static void Vert(Vector3 p, Vector3 n, Color c)
        {
            Verts.Add(p);
            Normals.Add(n);
            Colors.Add(c);
        }

        private static void Quad(int a, int b, int c, int d)
        {
            Tris.Add(a);
            Tris.Add(b);
            Tris.Add(c);
            Tris.Add(a);
            Tris.Add(c);
            Tris.Add(d);
        }

        private static Mesh SaveMesh()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh();
            }
            mesh.Clear();
            mesh.name = "LaneDressing";
            mesh.indexFormat = Verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(Verts);
            mesh.SetNormals(Normals);
            mesh.SetColors(Colors);
            mesh.SetTriangles(Tris, 0);
            mesh.RecalculateBounds();
            // Room for the sway (<= 0.15 m) so culling never clips a swaying tip.
            Bounds bounds = mesh.bounds;
            bounds.Expand(0.4f);
            mesh.bounds = bounds;
            if (isNew)
            {
                BuilderUtil.EnsureFolder(WaterSurfaceBuilder.DataDir);
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static Material DressingMaterial()
        {
            Shader shader = Shader.Find("MyVrGame/LaneDressing");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Shader MyVrGame/LaneDressing not found (compile error?).");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(WaterSurfaceBuilder.MaterialsDir);
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = shader;
            mat.SetColor("_Tint", Color.white);
            mat.SetVector("_FlowDir", new Vector4(1f, 0f, 0f, 0f));
            // 0.12 m tip swing at 0.5 Hz (= 300 / 600, loops at the water time wrap), gusts travel downstream.
            mat.SetVector("_Sway", new Vector4(0.12f, 300f / WaterTime.WrapSeconds, 0.12f, 0.4f));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
