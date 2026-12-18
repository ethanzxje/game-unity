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
        /// <summary>Outputs of the removed visible bed (mesh, albedo, caustics, material), deleted by each build.</summary>
        public static readonly string[] RemovedBedAssets =
        {
            DataDir + "/LagoonBed.asset",
            TexturesDir + "/T_LagoonBed.png",
            TexturesDir + "/T_LagoonCaustics.png",
            MaterialsDir + "/M_LagoonBed.mat",
        };

        /// <summary>Materials of the removed drifting leaves and flecks on the current lane, deleted by each build.</summary>
        public static readonly string[] RemovedLeafAssets =
        {
            MaterialsDir + "/M_WaterLeaf.mat",
            MaterialsDir + "/M_WaterLeafMoss.mat",
            MaterialsDir + "/M_WaterLeafWood.mat",
            MaterialsDir + "/M_WaterFleck.mat",
        };
        public const string LagoonTexturePath = TexturesDir + "/T_WaterLagoon.asset";

        /// <summary>Lagoon data texture: square covering [-LagoonRange, LagoonRange] on X and Z, LagoonTexels per side.</summary>
        public const float LagoonRange = 56f;
        public const int LagoonTexels = 512;

        /// <summary>
        /// Open sea (user request 2026-12-12: "no ground, only the middle of the sea"): no visible bed, no bank, no
        /// shore. The baked depth is this many metres everywhere, so the Beer-Lambert body is fully the deep colour
        /// (transmittance exp(-0.6 x 60) ~ 0, the surface is effectively opaque) and the shore-foam distance is never
        /// reached. The sea floor is modelled as a square far wider than the texture, so its clamped edge texels are deep too.
        /// </summary>
        public const float OpenSeaDepth = 30f;
        public const float OpenSeaHalfSize = 1000f;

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

        /// <summary>World wind direction of the ripple cascades (deg, close to the longest wave at 20 deg).</summary>
        public const float WindDirectionDeg = 20f;

        /// <summary>
        /// Water rebuild 2026-12-12 (decision log): slope statistics of Cox-Munk light wind (1-2 m/s), total mean-square
        /// slope ~0.0105 = cascade A 0.0030 + cascade B 0.0038 (RippleSpectrum) + micro ripples below 3 cm 0.0015 +
        /// the Gerstner waves (~0.0022, <see cref="GerstnerMeanSquareSlope"/>). Values per axis go to the material;
        /// the shader moves what a pixel cannot resolve from the normal into roughness (WaterOptics). Pinned by
        /// WaterMaterialTests.
        /// </summary>
        public const float MicroMeanSquareSlope = 0.0015f;
        /// <summary>Variance scale of the calm (glassy) and the rippled wind patches: 2.8x apart, mean ~0.95.</summary>
        public static readonly Vector2 WindPatchVarianceScale = new Vector2(0.5f, 1.4f);
        /// <summary>Extra per-axis slope variance inside a current lane (rougher, less mirror-like).</summary>
        public const float LaneVariancePerAxis = 0.002f;
        /// <summary>Sun glint: intensity, soft LDR peak (0.5: sparkles, never white blobs; user report 2026-12-12).</summary>
        public static readonly Vector4 SunSpecular = new Vector4(0.6f, 0.5f, 0f, 0f);
        public const float FresnelF0 = 0.02f; // water, IOR 1.33
        public const float ReflectionWeight = 1f;
        /// <summary>Gauss-Hermite tap spread of the vertical reflection smear (sqrt 3 sigmas) and the n.v floor of its mip.</summary>
        public const float ReflectionTapSpread = 1.7320508f;
        public const float ReflectionMinNdv = 0.1f;
        /// <summary>Macro layer: cascade A frame 0 at 0.06 tiles/m (~17 m), slope x0.3 (small: broad smooth slopes
        /// made large glint blobs), slow drift (n/600 tiles/s).</summary>
        public static readonly Vector4 MacroParams = new Vector4(0.06f, 0.3f, 1f / WaterTime.WrapSeconds, -2f / WaterTime.WrapSeconds);

        /// <summary>
        /// Water body (04-art-direction "Water: Color", palette one step lighter at the same hue and saturation by user
        /// request 2026-12-12): shallow #71BCAC (was #5FB3A1), deep / in-scatter #266B6D (was #1F5C5E); per-channel
        /// absorption k (1/m). The shallow colour is reproduced at <see cref="PaletteRefDepth"/> m and view cosine
        /// <see cref="PaletteRefNdv"/> (WaterAbsorption.BedColorForShallow).
        /// </summary>
        public static readonly Color ShallowColor = new Color32(0x71, 0xBC, 0xAC, 0xFF);
        public static readonly Color DeepColor = new Color32(0x26, 0x6B, 0x6D, 0xFF);
        public static readonly Vector3 Absorption = new Vector3(1.5f, 0.6f, 0.95f);
        public const float PaletteRefDepth = 0.3f;
        public const float PaletteRefNdv = 0.5f;
        /// <summary>Mean albedo of T_LagoonBed (sand + pebbles), linear: what the real bed adds through the alpha blend.</summary>
        public static readonly Vector3 BedAlbedoLinear = new Vector3(0.32f, 0.27f, 0.19f);

        public const string RippleAPath = TexturesDir + "/T_WaterRippleA.png";
        public const string RippleBPath = TexturesDir + "/T_WaterRippleB.png";

        /// <summary>Mean-square slope (both axes) of the lagoon's Gerstner waves: sum (a k)^2 / 2.</summary>
        public static float GerstnerMeanSquareSlope()
        {
            float sum = 0f;
            foreach (WaveComponent w in LagoonWaves)
            {
                float ak = w.amplitude * 2f * Mathf.PI / w.wavelength;
                sum += ak * ak * 0.5f;
            }
            return sum;
        }

        /// <summary>
        /// Luminance of the irradiance on a horizontal surface under the scene's current light (sun colour x intensity x
        /// sin(elevation) + ambient from above), the reference the water palette is matched at (_IrradianceRef).
        /// Mirrors the shader's GetMainLight + SampleSH(up) term; call after the scene's sun and ambient are set.
        /// </summary>
        public static float ReferenceIrradiance()
        {
            float sun = 0f;
            Light s = RenderSettings.sun;
            if (s != null)
            {
                Color c = s.color.linear * s.intensity;
                sun = Luminance(c) * Mathf.Max(0f, -s.transform.forward.y);
            }
            Color ambient;
            if (RenderSettings.ambientMode == AmbientMode.Skybox)
            {
                var result = new Color[1];
                RenderSettings.ambientProbe.Evaluate(new[] { Vector3.up }, result);
                ambient = result[0];
            }
            else
            {
                ambient = RenderSettings.ambientSkyColor.linear * RenderSettings.ambientIntensity;
            }
            return Mathf.Max(sun + Luminance(ambient), 0.05f);
        }

        private static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        private static Vector3 Linear(Color c)
        {
            Color l = c.linear;
            return new Vector3(l.r, l.g, l.b);
        }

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
            // Looping ripple cascades from the capillary-gravity spectrum (RippleSpectrum); A is also the macro layer.
            var cascadeA = new RippleCascade(RippleSpectrum.LagoonCascadeA);
            var cascadeB = new RippleCascade(RippleSpectrum.LagoonCascadeB);
            Texture2DArray rippleA = EnsureRippleArray(RippleAPath, cascadeA);
            Texture2DArray rippleB = EnsureRippleArray(RippleBPath, cascadeB);
            // The two rigidly scrolling normal maps are gone (replaced by the cascades, no Low-tier use either).
            AssetDatabase.DeleteAsset(TexturesDir + "/T_WaterNormalA.png");
            AssetDatabase.DeleteAsset(TexturesDir + "/T_WaterNormalB.png");
            Texture2D foam = EnsureFoamNoise("T_WaterFoam");
            Texture2D lagoon = BakeLagoonTexture(bed);
            float irradianceRef = ReferenceIrradiance();
            var rippleSet = new RippleTextures { a = rippleA, b = rippleB, cascadeA = cascadeA, cascadeB = cascadeB };
            Material water = WaterMaterial("M_Water", false, rippleSet, foam, lagoon, irradianceRef);
            WaterMaterial("M_Water_Opaque", true, rippleSet, foam, lagoon, irradianceRef);
            // Open sea, no visible bed (user request 2026-12-12): drop the old bed / bank outputs.
            foreach (string stale in RemovedBedAssets)
            {
                AssetDatabase.DeleteAsset(stale);
            }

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

            // No drifting leaves / flecks on the lane (user request 2026-12-12: remove the white, green and brown
            // strings); WaterLeaves and MyVrGame/WaterMarker are kept, unused.
            foreach (string stale in RemovedLeafAssets)
            {
                AssetDatabase.DeleteAsset(stale);
            }

            var applier = root.AddComponent<WaterSurfaceApplier>();
            BuilderUtil.SetRef(applier, "surface", filter);

            AssetDatabase.SaveAssets();
            log.AppendLine($"water: source + anchor + {waves.Count} waves (total amplitude {waves.TotalAmplitude * 1000f:F0} mm), " +
                           $"open sea {OpenSeaDepth:F0} m deep (no bed mesh), lagoon texture {LagoonTexels}^2, materials M_Water + M_Water_Opaque, " +
                           $"ripple arrays A {RippleSpectrum.LagoonCascadeA.frames} x {RippleSpectrum.LagoonCascadeA.texels}^2 + B {RippleSpectrum.LagoonCascadeB.frames} x {RippleSpectrum.LagoonCascadeB.texels}^2, " +
                           $"reference irradiance {irradianceRef:F2}");
        }

        /// <summary>The RowingPool current lane: one source for the physics (WaterSource) and the baked flow texture.</summary>
        /// <remarks>Off since 2026-12-12 (user decision): no current anywhere; the straight lane read as a stripe across the
        /// sea. The settings stay for a later level, and the baked texture carries no flow while it is off.</remarks>
        public static CurrentLaneSettings Lane()
        {
            return new CurrentLaneSettings
            {
                enabled = false,
                laneZ = RowingPoolLayout.CurrentLaneZ,
                coreHalfWidth = RowingPoolLayout.CurrentCoreHalfWidth,
                rampWidth = RowingPoolLayout.CurrentRampWidth,
                speed = RowingPoolLayout.CurrentSpeed,
                xMin = -RowingPoolLayout.HalfSize,
                xMax = RowingPoolLayout.HalfSize,
            };
        }

        /// <summary>The (invisible) sea floor of the RowingPool baked into the lagoon texture: flat, <see cref="OpenSeaDepth"/> deep, no shore.</summary>
        public static LagoonBed CreateBed()
        {
            return new LagoonBed(RowingPoolLayout.WaterLevel, OpenSeaHalfSize, OpenSeaDepth, OpenSeaDepth, 1f, 1f, 0f,
                new Vector4[0]);
        }

        /// <summary>Bake bed height, shore distance and the current into one RGBAHalf texture (see Water.shader).</summary>
        private static Texture2D BakeLagoonTexture(LagoonBed bed)
        {
            CurrentLaneSettings laneSettings = Lane();
            CurrentField current = laneSettings.enabled ? laneSettings.Create() : null; // the same lane the WaterSource gives physics
            var baked = new Texture2D(LagoonTexels, LagoonTexels, TextureFormat.RGBAHalf, false, true);
            var px = new Color[LagoonTexels * LagoonTexels];
            float size = 2f * LagoonRange;
            for (int j = 0; j < LagoonTexels; j++)
            {
                for (int i = 0; i < LagoonTexels; i++)
                {
                    float x = -LagoonRange + (i + 0.5f) * size / LagoonTexels;
                    float z = -LagoonRange + (j + 0.5f) * size / LagoonTexels;
                    Vector2 v = current != null ? current.VelocityAt(x, z) : Vector2.zero;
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

        public const string Sea1CoastPath = TexturesDir + "/T_Sea1Waterline.asset";
        public const string Sea1WaterPath = MaterialsDir + "/M_Sea1Water.mat";
        private const int CoastTexels = 1024;
        private const float CoastMin = -96f;
        private const float CoastSize = 192f;
        public const float CoastBand = 1.30f;

        /// <summary>Match the active Sea1 sky and bake a local, visual-only waterline from the unchanged geometry.</summary>
        public static void ApplySea1Look(Scene scene, Transform coast, StringBuilder log)
        {
            WaterSurfaceApplier applier = Sea1Builder.InScene<WaterSurfaceApplier>(scene);
            var renderer = applier.GetComponentInChildren<MeshRenderer>();
            WaterSource source = applier.GetComponent<WaterSource>();
            Material baseline = renderer.sharedMaterial;
            var surface = new Material(baseline);
            surface.name = "M_Sea1Water";
            // The active scene reflection is the SunsetCool cubemap, not the RowingPool HDRI projected around (0,0).
            surface.DisableKeyword("_WATER_WORLD_REFL");
            surface.SetFloat("_WorldRefl", 0f);
            surface.SetTexture("_WorldReflection", null);
            surface.EnableKeyword("_WATER_COAST");
            surface.SetFloat("_CoastEnabled", 1f);
            // The Sea1 branch samples its own broad, stable sky lobe. Keep the alternate three-tap variant out.
            surface.DisableKeyword("_WATER_REFL_STRETCH");
            surface.SetFloat("_ReflStretch", 0f);
            surface.SetTexture("_CoastTex", BakeSea1Waterline(coast, source.LevelY, log));
            surface.SetVector("_CoastRect", new Vector4(CoastMin, CoastMin, 1f / CoastSize, CoastBand));
            Material saved = AssetDatabase.LoadAssetAtPath<Material>(Sea1WaterPath);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(surface, Sea1WaterPath);
                saved = surface;
            }
            else
            {
                EditorUtility.CopySerialized(surface, saved);
                UnityEngine.Object.DestroyImmediate(surface);
                EditorUtility.SetDirty(saved);
            }
            renderer.sharedMaterial = saved;
        }

        private static Texture2D BakeSea1Waterline(Transform coast, float level, StringBuilder log)
        {
            var distances = new byte[CoastTexels * CoastTexels];
            for (int i = 0; i < distances.Length; i++)
            {
                distances[i] = 255;
            }
            int intersections = 0;
            foreach (MeshFilter filter in coast.GetComponentsInChildren<MeshFilter>())
            {
                Mesh model = filter.sharedMesh;
                Renderer r = filter.GetComponent<Renderer>();
                if (model == null || r == null || !r.enabled ||
                    r.bounds.min.y > level || r.bounds.max.y <= level ||
                    filter.name.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase) ||
                    filter.name.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase) ||
                    filter.name.EndsWith("_LOD3", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Vector3[] vertices = model.vertices;
                Matrix4x4 toWorld = filter.transform.localToWorldMatrix;
                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = toWorld.MultiplyPoint3x4(vertices[i]);
                }
                int[] triangles = model.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    if (TryWaterline(vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]],
                        level, out Vector2 a, out Vector2 b))
                    {
                        PaintWaterline(distances, CoastTexels, CoastMin, CoastSize, CoastBand, a, b);
                        intersections++;
                    }
                }
            }
            if (intersections == 0)
            {
                throw new InvalidOperationException("Sea1 waterline: the visible shore meshes did not touch the water.");
            }

            log.AppendLine($"Sea1 waterline: {intersections} segments, {CoastTexels} px across {CoastSize:F0} m, lights/physics untouched");
            return SaveWaterline(Sea1CoastPath, distances, CoastTexels, true);
        }

        internal static Texture2D SaveWaterline(string path, byte[] values, int size, bool mips)
        {
            var baked = new Texture2D(size, size, TextureFormat.R8, mips, true)
            {
                name = Path.GetFileNameWithoutExtension(path),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear,
            };
            baked.SetPixelData(values, 0);
            baked.Apply(mips, false);
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(baked, path);
                existing = baked;
            }
            else
            {
                EditorUtility.CopySerialized(baked, existing);
                UnityEngine.Object.DestroyImmediate(baked);
                EditorUtility.SetDirty(existing);
            }
            return existing;
        }

        /// <summary>Intersect a triangle with the horizontal water plane, returning its segment in world XZ.</summary>
        public static bool TryWaterline(Vector3 a, Vector3 b, Vector3 c, float level, out Vector2 start, out Vector2 end)
        {
            start = end = default;
            bool ab = Cross(a, b, level, out Vector2 x);
            bool bc = Cross(b, c, level, out Vector2 y);
            bool ca = Cross(c, a, level, out Vector2 z);
            if (!ab && !bc && !ca)
            {
                return false;
            }
            start = ab ? x : y;
            end = ca ? z : y;
            return (end - start).sqrMagnitude > 1e-10f;
        }

        private static bool Cross(Vector3 a, Vector3 b, float level, out Vector2 p)
        {
            if ((a.y > level) == (b.y > level))
            {
                p = default;
                return false;
            }
            Vector3 hit = Vector3.LerpUnclamped(a, b, (level - a.y) / (b.y - a.y));
            p = new Vector2(hit.x, hit.z);
            return true;
        }

        /// <summary>Write the nearest distance to a shoreline segment, leaving all deep-water pixels at 255.</summary>
        public static void PaintWaterline(byte[] map, int texels, float min, float size, float band, Vector2 a, Vector2 b)
        {
            float unit = size / texels;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - band - min) / unit));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - band - min) / unit));
            int x1 = Mathf.Min(texels - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + band - min) / unit));
            int y1 = Mathf.Min(texels - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + band - min) / unit));
            Vector2 axis = b - a;
            float inv = 1f / Mathf.Max(axis.sqrMagnitude, 1e-8f);
            float bandSquared = band * band;
            for (int y = y0; y <= y1; y++)
            {
                float z = min + (y + 0.5f) * unit;
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(min + (x + 0.5f) * unit, z) - a;
                    Vector2 fromLine = q - axis * Mathf.Clamp01(Vector2.Dot(q, axis) * inv);
                    float d = fromLine.sqrMagnitude;
                    if (d < bandSquared)
                    {
                        byte next = (byte)Mathf.RoundToInt(255f * Mathf.Sqrt(d) / band);
                        int index = y * texels + x;
                        if (next < map[index])
                        {
                            map[index] = next;
                        }
                    }
                }
            }
        }

        // --- Procedural textures (no downloads): periodic sums of waves, so they tile exactly.

        private struct RippleTextures
        {
            public Texture2DArray a;
            public Texture2DArray b;
            public RippleCascade cascadeA;
            public RippleCascade cascadeB;
        }

        /// <summary>
        /// Bake a looping ripple cascade into a flipbook PNG (frames left to right, top to bottom; RG = slope / range,
        /// 0.5 = flat) and import it as a Texture2DArray (one slice per frame), ASTC 4x4 on Android, mips on. Deterministic
        /// (seeded spectrum), so a re-run rewrites the same bytes and skips the reimport of the pixels.
        /// </summary>
        private static Texture2DArray EnsureRippleArray(string path, RippleCascade cascade)
        {
            RippleCascadeSpec spec = cascade.Spec;
            int r = spec.texels;
            int cols = Mathf.Max(1, 2048 / r);
            int rows = (spec.frames + cols - 1) / cols;
            int width = cols * r;
            int height = rows * r;
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 128, 255);
            }
            float inv = 1f / cascade.SlopeRange;
            var sx = new float[r * r];
            var sy = new float[r * r];
            var re = new double[r];
            var im = new double[r];
            for (int f = 0; f < spec.frames; f++)
            {
                cascade.BakeFrame(f, sx, sy, re, im);
                int x0 = (f % cols) * r;
                int y0 = (rows - 1 - f / cols) * r; // PNG rows count from the bottom in SetPixels32; frame 0 = top left
                for (int j = 0; j < r; j++)
                {
                    int row = (y0 + j) * width + x0;
                    for (int i = 0; i < r; i++)
                    {
                        int k = j * r + i;
                        pixels[row + i] = new Color32(Encode(sx[k] * inv), Encode(sy[k] * inv), 128, 255);
                    }
                }
            }
            WritePngBytes(path, width, height, pixels);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.Texture2DArray;
            settings.flipbookColumns = cols;
            settings.flipbookRows = rows;
            importer.SetTextureSettings(settings);
            importer.textureShape = TextureImporterShape.Texture2DArray;
            importer.sRGBTexture = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            // Default platform (Editor captures, PC): BC7, not DXT1 (5/6-bit channels band the 8-bit slope data).
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                // 4x4: 6x6 blocks show as faceted ripples and feed specular aliasing. 1 byte per texel.
                name = "Android", overridden = true, maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_4x4,
                textureCompression = TextureImporterCompression.Compressed,
            });
            importer.SaveAndReimport();
            var array = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (array == null || array.depth != spec.frames)
            {
                throw new InvalidOperationException($"{path}: expected a Texture2DArray with {spec.frames} slices.");
            }
            return array;
        }

        private static byte Encode(float v)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt((v * 0.5f + 0.5f) * 255f), 0, 255);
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

        /// <summary>Encode <paramref name="pixels"/> to a PNG at <paramref name="path"/> (rewritten only when the bytes
        /// differ) and import it synchronously.</summary>
        private static void WritePngBytes(string path, int width, int height, Color32[] pixels)
        {
            BuilderUtil.EnsureFolder(TexturesDir);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            if (!(File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(png)))
            {
                File.WriteAllBytes(path, png);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Texture2D WritePng(string path, int size, Color32[] pixels, TextureImporterType type, bool srgb = false)
        {
            WritePngBytes(path, size, size, pixels);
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

        /// <summary>M_Water (premultiplied alpha, absorption body) or M_Water_Opaque (opaque fallback), values reapplied
        /// each run. The world cubemap (_WorldReflection, box, _IrradianceRef.y) belongs to KarstPlaceholderBuilder and
        /// is kept; without it the shader falls back to the scene's environment reflection.</summary>
        private static Material WaterMaterial(string name, bool opaque, RippleTextures ripples, Texture2D foam, Texture2D lagoon, float irradianceRef)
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

            // Body: palette + absorption; the bed term reproduces the shallow colour at the reference depth / view.
            mat.SetColor("_ShallowColor", ShallowColor);
            mat.SetColor("_DeepColor", DeepColor);
            mat.SetVector("_Absorption", new Vector4(Absorption.x, Absorption.y, Absorption.z, 0f));
            Vector3 bedTerm = WaterAbsorption.BedColorForShallow(Absorption, Linear(DeepColor), Linear(ShallowColor), PaletteRefDepth, PaletteRefNdv);
            mat.SetVector("_BedColor", new Vector4(bedTerm.x, bedTerm.y, bedTerm.z, 0f));
            Vector3 bedEstimate = BedAlbedoLinear * irradianceRef; // the real bed's radiance under the reference light
            mat.SetVector("_BedEstimate", new Vector4(bedEstimate.x, bedEstimate.y, bedEstimate.z, 0f));
            Vector4 iref = mat.GetVector("_IrradianceRef");
            iref.x = irradianceRef;
            if (iref.y <= 0f)
            {
                iref.y = irradianceRef;
            }
            mat.SetVector("_IrradianceRef", iref);

            // Ripple cascades and slope statistics (per axis = mean-square slope / 2).
            RippleCascadeSpec a = ripples.cascadeA.Spec;
            RippleCascadeSpec b = ripples.cascadeB.Spec;
            mat.SetTexture("_RippleA", ripples.a);
            mat.SetTexture("_RippleB", ripples.b);
            mat.SetVector("_RippleAParams", new Vector4(1f / a.tileSize, ripples.cascadeA.SlopeRange, a.frames, a.FramesPerSecond));
            mat.SetVector("_RippleBParams", new Vector4(1f / b.tileSize, ripples.cascadeB.SlopeRange, b.frames, b.FramesPerSecond));
            float ra = a.rotationDeg * Mathf.Deg2Rad;
            float rb = b.rotationDeg * Mathf.Deg2Rad;
            mat.SetVector("_RippleRot", new Vector4(Mathf.Cos(ra), Mathf.Sin(ra), Mathf.Cos(rb), Mathf.Sin(rb)));
            mat.SetVector("_RippleBand", new Vector4(Mathf.Log(a.minWavelength, 2f), Mathf.Log(a.maxWavelength, 2f),
                Mathf.Log(b.minWavelength, 2f), Mathf.Log(b.maxWavelength, 2f)));
            mat.SetVector("_SlopeVar", new Vector4(a.meanSquareSlope * 0.5f, b.meanSquareSlope * 0.5f,
                MicroMeanSquareSlope * 0.5f, GerstnerMeanSquareSlope() * 0.5f));
            mat.SetVector("_WindPatchVar", new Vector4(WindPatchVarianceScale.x, WindPatchVarianceScale.y, LaneVariancePerAxis, 0f));
            mat.SetFloat("_FlowPeriod", 3f);
            mat.SetVector("_MacroParams", MacroParams);

            // Light: every value set here, none left to shader defaults.
            mat.SetFloat("_FresnelF0", FresnelF0);
            mat.SetVector("_ReflectionParams", new Vector4(ReflectionWeight, ReflectionTapSpread, ReflectionMinNdv, 0f));
            mat.SetVector("_SunSpec", SunSpecular);
            mat.SetFloat("_ReflStretch", 1f);
            mat.EnableKeyword("_WATER_REFL_STRETCH");
            bool hasWorld = mat.GetTexture("_WorldReflection") != null;
            mat.SetFloat("_WorldRefl", hasWorld ? 1f : 0f);
            if (hasWorld)
            {
                mat.EnableKeyword("_WATER_WORLD_REFL");
            }
            else
            {
                mat.DisableKeyword("_WATER_WORLD_REFL");
            }

            // Foam: streak tile 8 m across the flow, 24 m along it (the texture cells are ~12:1 already). Shore band
            // capped at 50 % opacity and a muted off-white, so the waterline never goes white (user report 2026-12-12).
            mat.SetVector("_FoamParams", new Vector4(0.125f, 0.333f, 0.8f, 0.25f));
            mat.SetVector("_ShoreFoam", new Vector4(0.2f, 0.5f, RowingPoolLayout.CurrentSpeed, 0.5f));
            mat.SetColor("_FoamColor", new Color32(0xDD, 0xD8, 0xCB, 0xFF)); // warm off-white, never pure white
            mat.SetTexture("_FoamTex", foam);
            mat.SetTexture("_LagoonTex", lagoon);
            float size = 2f * LagoonRange;
            mat.SetVector("_LagoonRect", new Vector4(-LagoonRange, -LagoonRange, 1f / size, 1f / size));
            mat.SetFloat("_Opaque", opaque ? 1f : 0f);
            if (opaque)
            {
                mat.EnableKeyword("_WATER_OPAQUE");
                mat.SetFloat("_SrcBlend", 1f);
                mat.SetFloat("_DstBlend", 0f);
                mat.SetFloat("_ZWrite", 1f);
                // Still opaque (< 2500) but after the boat's water mask (2440), which hides the water inside the hull.
                mat.renderQueue = 2490;
            }
            else
            {
                mat.DisableKeyword("_WATER_OPAQUE");
                // Premultiplied alpha (One, OneMinusSrcAlpha): the body's per-channel absorption and the additive sun
                // glint are written as premultiplied colour, so a glint over clear shallows is not clamped away.
                mat.SetFloat("_SrcBlend", 1f);
                mat.SetFloat("_DstBlend", 10f);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = 2990;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
