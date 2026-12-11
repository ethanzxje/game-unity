using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MyVrGame.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Track B (water) owns this file: the wave set, the water source (anchor registration), the water surface and
    /// its applier in the <c>RowingPool</c> scene, from <see cref="RowingPoolLayout"/>. Called by
    /// <see cref="RowingPoolBuilder"/> with the open scene. Idempotent.
    /// </summary>
    public static class WaterSurfaceBuilder
    {
        public const string DataDir = SceneBuilder.CodeRoot + "/Data/Water";
        public const string AnchorPath = SceneBuilder.CodeRoot + "/Data/Anchors/WaterAnchor.asset";
        public const string WaveSetPath = DataDir + "/RowingPoolWaves.asset";
        public const string TexturesDir = SceneBuilder.CodeRoot + "/Art/Textures/Water";
        public const string MaterialsDir = SceneBuilder.CodeRoot + "/Art/Materials";
        public const string BedMeshPath = DataDir + "/LagoonBed.asset";
        public const string LagoonTexturePath = TexturesDir + "/T_WaterLagoon.asset";

        /// <summary>Lagoon data texture: square covering [-LagoonRange, LagoonRange] on X and Z, LagoonTexels per side.</summary>
        public const float LagoonRange = 56f;
        public const int LagoonTexels = 512;

        /// <summary>Bank around the lagoon (the bed model beyond the edge): width and height above the level (m).</summary>
        public const float BankWidth = 3f;
        public const float BankHeight = 1.2f;

        /// <summary>Rubble shelf around static footprints (rock wall): the bed rises to this depth (m) at the face over this width (m).</summary>
        public const float RubbleShelfWidth = 1.5f;
        public const float RubbleShelfDepth = 0.4f;

        /// <summary>
        /// The wave set of the calm lagoon: 4 components, total amplitude 0.022 m, wavelengths 0.7–3 m. The long ones
        /// (≥ 1.5 m) stay ≤ 5 mm: the boat at rest follows them and their yaw reaches the camera (decision log
        /// 2026-12-11, 02-gameplay.md "At rest on the lagoon waves").
        /// </summary>
        public static readonly WaveComponent[] LagoonWaves =
        {
            new WaveComponent(20f, 3.0f, 0.005f, 1f, 0.00f),
            new WaveComponent(-35f, 1.9f, 0.004f, 1f, 0.31f),
            new WaveComponent(75f, 1.1f, 0.008f, 1f, 0.62f),
            new WaveComponent(130f, 0.7f, 0.005f, 1f, 0.17f),
        };

        /// <summary>Wind direction of the ripple normal maps (deg in texture space, close to the longest wave at 20 deg).</summary>
        public const float WindDirectionDeg = 20f;

        /// <summary>
        /// Water look (anti "plastic" pass, 2026-12-12). Perceptual roughness near / far and the distance ramp: the fine
        /// normals fade out beyond 10 m (anti-shimmer), so far water must get rougher, not become a mirror. Sun glint is a
        /// GGX lobe with a soft LDR shoulder. Ranges are pinned by WaterMaterialTests.
        /// </summary>
        public static readonly Vector4 Roughness = new Vector4(0.12f, 0.36f, 6f, 40f);
        public static readonly Vector4 RoughnessVariation = new Vector4(0.35f, 0.12f, 0f, 0f);
        public static readonly Vector4 SunSpecular = new Vector4(1f, 0.75f, 0f, 0f);
        public static readonly Vector4 BodyLight = new Vector4(0.72f, 1.18f, 0.25f, 0.6f);
        public const float FresnelF0 = 0.02f; // water, IOR 1.33
        public const float ReflectionWeight = 1f;

        public static void Build(Scene scene, StringBuilder log)
        {
            BuilderUtil.EnsureFolder(DataDir);
            WaterAnchor anchor = BuilderUtil.LoadOrCreate<WaterAnchor>(AnchorPath);

            WaveSet waves = BuilderUtil.LoadOrCreate<WaveSet>(WaveSetPath);
            waves.Configure(LagoonWaves);
            EditorUtility.SetDirty(waves);
            string problem = waves.Validate();
            if (problem.Length > 0)
            {
                throw new System.InvalidOperationException("WaveSet invalid: " + problem);
            }

            LagoonBed bed = CreateBed();
            // Wind-driven ripple spectrum (see EnsureNormalMap): A = the larger ripples (also the macro normal), B = fine.
            Texture2D normalA = EnsureNormalMap("T_WaterNormalA", 11, 2, 18, 0.9f, WindDirectionDeg);
            Texture2D normalB = EnsureNormalMap("T_WaterNormalB", 27, 5, 40, 0.6f, WindDirectionDeg + 25f);
            Texture2D foam = EnsureFoamNoise("T_WaterFoam");
            Texture2D lagoon = BakeLagoonTexture(bed);
            Material water = WaterMaterial("M_Water", false, normalA, normalB, foam, lagoon);
            WaterMaterial("M_Water_Opaque", true, normalA, normalB, foam, lagoon);
            Mesh bedMesh = BuildBedMesh(bed);
            Texture2D bedTex = EnsureBedTexture("T_LagoonBed");
            Material bedMat = RowingPoolBuilder.LitMaterial("M_LagoonBed", Color.white, 0.9f);
            bedMat.SetTexture("_BaseMap", bedTex);
            EditorUtility.SetDirty(bedMat);

            // RowingPoolBuilder hands over a fresh scene, so a second "Water" root cannot exist here.
            var root = new GameObject("Water");
            var surfaceGo = new GameObject("Surface");
            surfaceGo.transform.SetParent(root.transform, false);
            var filter = surfaceGo.AddComponent<MeshFilter>();
            var renderer = surfaceGo.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = water;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.allowOcclusionWhenDynamic = false;

            var bedGo = new GameObject("LagoonBed");
            bedGo.transform.SetParent(root.transform, false);
            bedGo.isStatic = true;
            bedGo.AddComponent<MeshFilter>().sharedMesh = bedMesh;
            var bedRenderer = bedGo.AddComponent<MeshRenderer>();
            bedRenderer.sharedMaterial = bedMat;

            var source = root.AddComponent<WaterSource>();
            BuilderUtil.SetRef(source, "anchor", anchor);
            BuilderUtil.SetRef(source, "waveSet", waves);
            var so = new SerializedObject(source);
            so.FindProperty("levelY").floatValue = RowingPoolLayout.WaterLevel;
            CurrentLaneSettings laneSettings = Lane();
            SerializedProperty lane = so.FindProperty("lane");
            lane.FindPropertyRelative("enabled").boolValue = laneSettings.enabled;
            lane.FindPropertyRelative("laneZ").floatValue = laneSettings.laneZ;
            lane.FindPropertyRelative("coreHalfWidth").floatValue = laneSettings.coreHalfWidth;
            lane.FindPropertyRelative("rampWidth").floatValue = laneSettings.rampWidth;
            lane.FindPropertyRelative("speed").floatValue = laneSettings.speed;
            lane.FindPropertyRelative("xMin").floatValue = laneSettings.xMin;
            lane.FindPropertyRelative("xMax").floatValue = laneSettings.xMax;
            so.ApplyModifiedPropertiesWithoutUndo();

            var leaves = root.AddComponent<WaterLeaves>();
            leaves.Configure(laneSettings, RowingPoolLayout.WaterLevel, WaterLeaves.MaxLeaves, WaterLeaves.MaxFlecks);
            var leafSo = new SerializedObject(leaves);
            leafSo.FindProperty("mesh").objectReferenceValue = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            leafSo.FindProperty("waveSet").objectReferenceValue = waves;
            leafSo.FindProperty("leafMoss").objectReferenceValue = MarkerMaterial("M_WaterLeafMoss", new Color32(0x6F, 0x8F, 0x4F, 0xFF));
            leafSo.FindProperty("leafWood").objectReferenceValue = MarkerMaterial("M_WaterLeafWood", new Color32(0x7A, 0x5A, 0x3C, 0xFF));
            leafSo.FindProperty("fleck").objectReferenceValue = MarkerMaterial("M_WaterFleck", new Color32(0xF4, 0xEE, 0xDF, 0xFF));
            leafSo.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.DeleteAsset(MaterialsDir + "/M_WaterLeaf.mat");

            var applier = root.AddComponent<WaterSurfaceApplier>();
            BuilderUtil.SetRef(applier, "surface", filter);

            AssetDatabase.SaveAssets();
            log.AppendLine($"water: source + anchor + {waves.Count} waves (total amplitude {waves.TotalAmplitude * 1000f:F0} mm), " +
                           $"bed mesh {bedMesh.triangles.Length / 3} tris, lagoon texture {LagoonTexels}^2, materials M_Water + M_Water_Opaque");
        }

        private static Material MarkerMaterial(string name, Color color)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Shader shader = Shader.Find("MyVrGame/WaterMarker");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader MyVrGame/WaterMarker not found (compile error?).");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_Color", color);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The RowingPool current lane: one source for the physics (WaterSource) and the baked flow texture.</summary>
        public static CurrentLaneSettings Lane()
        {
            return new CurrentLaneSettings
            {
                enabled = true,
                laneZ = RowingPoolLayout.CurrentLaneZ,
                coreHalfWidth = RowingPoolLayout.CurrentCoreHalfWidth,
                rampWidth = RowingPoolLayout.CurrentRampWidth,
                speed = RowingPoolLayout.CurrentSpeed,
                xMin = -RowingPoolLayout.HalfSize,
                xMax = RowingPoolLayout.HalfSize,
            };
        }

        /// <summary>The bed model of the RowingPool: layout numbers + a bank around the lagoon + the rock wall footprint.</summary>
        public static LagoonBed CreateBed()
        {
            Vector3 c = RowingPoolLayout.RockWallCenter;
            Vector3 size = RowingPoolLayout.RockWallSize;
            var footprint = new Vector4(c.x - size.x * 0.5f, c.z - size.z * 0.5f, c.x + size.x * 0.5f, c.z + size.z * 0.5f);
            return new LagoonBed(RowingPoolLayout.WaterLevel, RowingPoolLayout.HalfSize, RowingPoolLayout.DeepBedDepth,
                RowingPoolLayout.ShallowBedDepth, RowingPoolLayout.ShallowsWidth, BankWidth, BankHeight, new[] { footprint },
                RubbleShelfWidth, RubbleShelfDepth);
        }

        /// <summary>Bake bed height, shore distance and the current into one RGBAHalf texture (see Water.shader).</summary>
        private static Texture2D BakeLagoonTexture(LagoonBed bed)
        {
            CurrentField current = Lane().Create(); // the same lane the WaterSource gives physics
            var baked = new Texture2D(LagoonTexels, LagoonTexels, TextureFormat.RGBAHalf, false, true);
            var px = new Color[LagoonTexels * LagoonTexels];
            float size = 2f * LagoonRange;
            for (int j = 0; j < LagoonTexels; j++)
            {
                for (int i = 0; i < LagoonTexels; i++)
                {
                    float x = -LagoonRange + (i + 0.5f) * size / LagoonTexels;
                    float z = -LagoonRange + (j + 0.5f) * size / LagoonTexels;
                    Vector2 v = current.VelocityAt(x, z);
                    px[j * LagoonTexels + i] = new Color(bed.HeightAt(x, z), bed.ShoreDistanceAt(x, z), v.x, v.y);
                }
            }
            baked.SetPixels(px);
            baked.Apply(false, false);
            baked.wrapMode = TextureWrapMode.Clamp;
            baked.filterMode = FilterMode.Bilinear;
            baked.name = "T_WaterLagoon";
            BuilderUtil.EnsureFolder(TexturesDir);
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(LagoonTexturePath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(baked, LagoonTexturePath);
                return baked;
            }
            EditorUtility.CopySerialized(baked, existing);
            UnityEngine.Object.DestroyImmediate(baked);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Visible bed + bank: grid mesh from the same <see cref="LagoonBed"/> the texture is baked from.</summary>
        private static Mesh BuildBedMesh(LagoonBed bed)
        {
            var axis = new SortedSet<float>();
            for (float v = -40f; v <= 40f; v += 5f)
            {
                axis.Add(v);
            }
            for (float v = 40f; v <= 50.001f; v += 1f)
            {
                axis.Add(v);
                axis.Add(-v);
            }
            for (float v = 50f; v <= 53.001f; v += 0.5f)
            {
                axis.Add(v);
                axis.Add(-v);
            }
            // Finer lines around the rubble shelf of the rock wall footprint.
            Vector3 wc = RowingPoolLayout.RockWallCenter;
            Vector3 ws = RowingPoolLayout.RockWallSize;
            for (float d = 0f; d <= RubbleShelfWidth + 0.01f; d += 0.5f)
            {
                axis.Add(wc.x - ws.x * 0.5f - d);
                axis.Add(wc.x + ws.x * 0.5f + d);
                axis.Add(wc.z - ws.z * 0.5f - d);
                axis.Add(wc.z + ws.z * 0.5f + d);
            }
            foreach (float v in new[] { 56f, 60f, 64f, 80f, 100f })
            {
                axis.Add(v);
                axis.Add(-v);
            }
            var lines = new List<float>(axis);
            int n = lines.Count;
            var vertices = new Vector3[n * n];
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    vertices[j * n + i] = new Vector3(lines[i], bed.HeightAt(lines[i], lines[j]), lines[j]);
                }
            }
            var indices = new List<int>();
            for (int j = 0; j + 1 < n; j++)
            {
                for (int i = 0; i + 1 < n; i++)
                {
                    int a = j * n + i;
                    int b = a + 1;
                    int c = a + n;
                    int d = c + 1;
                    indices.AddRange(new[] { a, c, d, a, d, b }); // front face up
                }
            }
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BedMeshPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh();
            }
            mesh.Clear();
            mesh.name = "LagoonBed";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            var uvs = new Vector2[vertices.Length];
            for (int k = 0; k < vertices.Length; k++)
            {
                uvs[k] = new Vector2(vertices[k].x, vertices[k].z) * 0.25f; // 4 m per texture tile
            }
            mesh.uv = uvs;
            mesh.triangles = indices.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, BedMeshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        // --- Procedural textures (no downloads): periodic sums of waves, so they tile exactly.

        /// <summary>
        /// Tileable ripple normal map from a wind-wave spectrum: <c>Waves</c> cosines with integer frequencies (so the
        /// tile is periodic), frequencies log-spread over [minFreq, maxFreq] per tile, directions within +-70 deg of the
        /// wind (cos^2 spread; ~25 % of them opposite, as real capillary ripples) and height amplitude ~ f^-1.6, so
        /// slopes fall off slowly with frequency (broad ripples with finer ones on top). The old map was 14 random
        /// directions in a narrow band with equal slope per wave: uniform, cross-hatched bumps of one size = the
        /// "textured plastic sheet" look. The slope RMS is normalised to the old map's (same material strengths).
        /// </summary>
        private static Texture2D EnsureNormalMap(string name, int seed, int minFreq, int maxFreq, float strength, float windDeg)
        {
            const int size = 256;
            const int waves = 48;
            const int legacyWaves = 14;
            string path = TexturesDir + "/" + name + ".png";
            var rng = new System.Random(seed);
            var fx = new int[waves];
            var fy = new int[waves];
            var amp = new float[waves];
            var ph = new float[waves];
            double wind = windDeg * Math.PI / 180.0;
            for (int k = 0; k < waves; k++)
            {
                // cos^2 directional spread by rejection, a quarter travel against the wind.
                double spread;
                do
                {
                    spread = (rng.NextDouble() * 2.0 - 1.0) * (70.0 * Math.PI / 180.0);
                } while (rng.NextDouble() > Math.Cos(spread) * Math.Cos(spread));
                double angle = wind + spread + (rng.NextDouble() < 0.25 ? Math.PI : 0.0);
                double mag = minFreq * Math.Pow((double)maxFreq / minFreq, (k + rng.NextDouble()) / waves);
                fx[k] = (int)Math.Round(Math.Cos(angle) * mag);
                fy[k] = (int)Math.Round(Math.Sin(angle) * mag);
                if (fx[k] == 0 && fy[k] == 0)
                {
                    fx[k] = minFreq;
                }
                float f = Mathf.Sqrt(fx[k] * fx[k] + fy[k] * fy[k]);
                amp[k] = Mathf.Pow(f, -1.6f);
                ph[k] = (float)(rng.NextDouble() * Math.PI * 2.0);
            }
            var gx = new float[size * size];
            var gy = new float[size * size];
            double sumSq = 0.0;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    float dx = 0f;
                    float dy = 0f;
                    for (int k = 0; k < waves; k++)
                    {
                        float arg = 2f * Mathf.PI * (fx[k] * u + fy[k] * v) + ph[k];
                        float d = -Mathf.Sin(arg) * amp[k] * 2f * Mathf.PI;
                        dx += d * fx[k];
                        dy += d * fy[k];
                    }
                    gx[y * size + x] = dx;
                    gy[y * size + x] = dy;
                    sumSq += dx * dx + dy * dy;
                }
            }
            // Old map: legacyWaves unit-slope (2 pi) waves -> per-axis RMS 2 pi sqrt(n / 4), times strength * 0.12.
            float rms = (float)Math.Sqrt(sumSq / (2.0 * size * size));
            float target = 2f * Mathf.PI * Mathf.Sqrt(legacyWaves / 4f) * strength * 0.12f;
            float scale = target / Mathf.Max(rms, 1e-6f);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                var n = new Vector3(-gx[i] * scale, -gy[i] * scale, 1f).normalized;
                pixels[i] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f),
                    (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
            }
            return WritePng(path, size, pixels, TextureImporterType.NormalMap);
        }

        /// <summary>
        /// Tileable foam streaks: anisotropic periodic Worley cells (u = along the flow, cells 12-16x longer than wide),
        /// two octaves, R channel. The water shader maps u onto the current direction, so the streaks stretch with the
        /// flow (V3 / A1 review: round blobs read as cloud texture with no direction).
        /// </summary>
        private static Texture2D EnsureFoamNoise(string name)
        {
            const int size = 256;
            string path = TexturesDir + "/" + name + ".png";
            float[] low = Worley(size, 3, 12, 7);
            float[] high = Worley(size, 5, 24, 19);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.85f, 0.7f * low[i] + 0.3f * high[i])) * 255f);
                pixels[i] = new Color32(v, v, v, 255);
            }
            return WritePng(path, size, pixels, TextureImporterType.Default);
        }

        /// <summary>Tileable sand and pebble albedo for the bed: Worley cells = stones with per-cell tone, sand between.</summary>
        private static Texture2D EnsureBedTexture(string name)
        {
            const int size = 256;
            const int cells = 14;
            string path = TexturesDir + "/" + name + ".png";
            var rng = new System.Random(5);
            var pts = new Vector2[cells * cells];
            var tone = new float[cells * cells];
            for (int i = 0; i < pts.Length; i++)
            {
                pts[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
                tone[i] = 0.75f + 0.5f * (float)rng.NextDouble();
            }
            var sand = new Color(0.71f, 0.66f, 0.54f);
            var stone = new Color(0.60f, 0.58f, 0.52f);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * cells;
                    float v = (y + 0.5f) / size * cells;
                    int cx = Mathf.FloorToInt(u);
                    int cy = Mathf.FloorToInt(v);
                    float f1 = 10f;
                    float f2 = 10f;
                    int best = 0;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int gx = cx + ox;
                            int gy = cy + oy;
                            int id = ((gy % cells + cells) % cells) * cells + ((gx % cells + cells) % cells);
                            float px = gx + pts[id].x - u;
                            float py = gy + pts[id].y - v;
                            float d = Mathf.Sqrt(px * px + py * py);
                            if (d < f1)
                            {
                                f2 = f1;
                                f1 = d;
                                best = id;
                            }
                            else if (d < f2)
                            {
                                f2 = d;
                            }
                        }
                    }
                    float inside = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((f2 - f1) / 0.22f));
                    Color c = Color.Lerp(sand * 0.8f, stone * tone[best], inside);
                    pixels[y * size + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
                }
            }
            return WritePng(path, size, pixels, TextureImporterType.Default, true);
        }

        /// <summary>Periodic Worley F1 (1 at the feature point, 0 at 0.7 cell), <paramref name="cellsU"/> x <paramref name="cellsV"/> cells per tile.</summary>
        private static float[] Worley(int size, int cellsU, int cellsV, int seed)
        {
            var rng = new System.Random(seed);
            var points = new Vector2[cellsU * cellsV];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
            }
            var result = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * cellsU;
                    float v = (y + 0.5f) / size * cellsV;
                    int cx = Mathf.FloorToInt(u);
                    int cy = Mathf.FloorToInt(v);
                    float best = 10f;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int gx = cx + ox;
                            int gy = cy + oy;
                            Vector2 pt = points[((gy % cellsV + cellsV) % cellsV) * cellsU + ((gx % cellsU + cellsU) % cellsU)];
                            float px = gx + pt.x - u;
                            float py = gy + pt.y - v;
                            best = Mathf.Min(best, Mathf.Sqrt(px * px + py * py));
                        }
                    }
                    result[y * size + x] = 1f - Mathf.Clamp01(best / 0.7f);
                }
            }
            return result;
        }

        private static Texture2D WritePng(string path, int size, Color32[] pixels, TextureImporterType type, bool srgb = false)
        {
            BuilderUtil.EnsureFolder(TexturesDir);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            if (!(File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(png)))
            {
                File.WriteAllBytes(path, png);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 2; // grazing view: more costs fetch time on Quest
            importer.mipmapEnabled = true;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                // Normal maps get ASTC 4x4 (6x6 blocks show as faceted ripples and feed specular aliasing; 256^2 = 64 KB).
                name = "Android", overridden = true, maxTextureSize = size,
                format = type == TextureImporterType.NormalMap ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
            });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>M_Water (alpha-blended, depth tint) or M_Water_Opaque (opaque fallback), values reapplied each run.</summary>
        private static Material WaterMaterial(string name, bool opaque, Texture2D normalA, Texture2D normalB, Texture2D foam, Texture2D lagoon)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Shader shader = Shader.Find("MyVrGame/Water");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader MyVrGame/Water not found (compile error?).");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(MaterialsDir);
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            // 04-art-direction.md palette: shallow #5FB3A1 (<= 0.5 m), deep #1F5C5E (>= 3 m).
            mat.SetColor("_ShallowColor", new Color32(0x5F, 0xB3, 0xA1, 0xFF));
            mat.SetColor("_DeepColor", new Color32(0x1F, 0x5C, 0x5E, 0xFF));
            // Streak tile: 8 m across the flow, 24 m along it (the texture cells are ~12:1 already).
            mat.SetVector("_FoamParams", new Vector4(0.125f, 0.333f, 0.8f, 0.25f));
            mat.SetVector("_ShoreFoam", new Vector4(0.25f, 0.5f, 0f, 0f));
            mat.SetVector("_DepthRange", new Vector4(0.5f, 3f, 0f, 0f));
            mat.SetVector("_ClarityRange", new Vector4(0.3f, 1.5f, 0f, 0f));
            mat.SetFloat("_AlphaShallow", 0.35f);
            mat.SetColor("_FoamColor", new Color32(0xF4, 0xEE, 0xDF, 0xFF)); // warm off-white, never pure white
            // Look (anti "plastic"): every lighting value set here, none left to shader defaults.
            mat.SetFloat("_FresnelF0", FresnelF0);
            mat.SetVector("_ReflectionParams", new Vector4(ReflectionWeight, 0f, 0f, 0f));
            mat.SetVector("_RoughnessParams", Roughness);
            mat.SetVector("_RoughnessVar", RoughnessVariation);
            mat.SetVector("_SunSpec", SunSpecular);
            mat.SetVector("_BodyLight", BodyLight);
            mat.SetVector("_ShoreFoam", new Vector4(0.2f, 0.5f, RowingPoolLayout.CurrentSpeed, 0f));
            mat.SetTexture("_NormalA", normalA);
            mat.SetTexture("_NormalB", normalB);
            mat.SetTexture("_FoamTex", foam);
            mat.SetTexture("_LagoonTex", lagoon);
            // Drift in tiles/s is n/600 so the pattern repeats at the 600 s water time wrap.
            mat.SetVector("_NormalAParams", new Vector4(0.45f, 6f / WaterTime.WrapSeconds, 3f / WaterTime.WrapSeconds, 0.12f));
            mat.SetVector("_NormalBParams", new Vector4(1.1f, -3f / WaterTime.WrapSeconds, 6f / WaterTime.WrapSeconds, 0.08f));
            mat.SetFloat("_FlowPeriod", 3f);
            // Macro normal: normal A at 0.06 tiles/m (~17 m), slope x0.06, slow drift (n/600 tiles/s, 600 s wrap).
            mat.SetVector("_MacroParams", new Vector4(0.06f, 0.06f, 1f / WaterTime.WrapSeconds, -2f / WaterTime.WrapSeconds));
            float size = 2f * LagoonRange;
            mat.SetVector("_LagoonRect", new Vector4(-LagoonRange, -LagoonRange, 1f / size, 1f / size));
            mat.SetFloat("_Opaque", opaque ? 1f : 0f);
            if (opaque)
            {
                mat.EnableKeyword("_WATER_OPAQUE");
                mat.SetFloat("_SrcBlend", 1f);
                mat.SetFloat("_DstBlend", 0f);
                mat.SetFloat("_ZWrite", 1f);
                mat.renderQueue = 2000;
            }
            else
            {
                mat.DisableKeyword("_WATER_OPAQUE");
                mat.SetFloat("_SrcBlend", 5f);
                mat.SetFloat("_DstBlend", 10f);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = 2990;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
