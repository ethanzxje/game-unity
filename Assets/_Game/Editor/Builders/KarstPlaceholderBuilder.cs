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
    /// Placeholder karst towers around the <c>RowingPool</c> lagoon (procedural limestone lathes from
    /// <see cref="KarstTowerMesh"/>, palette of 04-art-direction.md) and the water's world reflection: a 256² cubemap
    /// of the static world (cliffs, rock wall, bank) + sky, captured at the lagoon centre at the water level and
    /// assigned to the water materials as <c>_WorldReflection</c> with box-projection parameters (decision log
    /// 2026-12-12, water rebuild). It does not touch <c>RenderSettings.customReflectionTexture</c> (the sky's per-preset
    /// cubemap). Called by <see cref="RowingPoolBuilder"/> with the open scene, after the water materials exist.
    /// Idempotent: meshes, texture, material and cubemap are rewritten on every run.
    /// </summary>
    public static class KarstPlaceholderBuilder
    {
        public const string MeshDir = WaterSurfaceBuilder.DataDir + "/Karst";
        public const string TexturePath = SceneBuilder.CodeRoot + "/Art/Textures/Karst/T_KarstPlaceholder.png";
        public const string ReflectionPath = WaterSurfaceBuilder.TexturesDir + "/WorldReflection_RowingPool.png";
        /// <summary>Face size of the world cubemap (ASTC 4x4 on Android: 6 x 256² x 1 B x 4/3 = 0.5 MB).</summary>
        public const int ReflectionSize = 256;

        /// <summary>Capture point (lagoon centre, just above the still level) and the projection box (world, m).</summary>
        public static readonly Vector3 Capture = new Vector3(0f, RowingPoolLayout.WaterLevel + 0.05f, 0f);
        public static readonly Vector3 BoxMin = new Vector3(-150f, RowingPoolLayout.WaterLevel - 5f, -150f);
        public static readonly Vector3 BoxMax = new Vector3(150f, RowingPoolLayout.WaterLevel + 150f, 150f);

        // 04-art-direction.md palette: limestone, limestone shadow, moss.
        public static readonly Color Limestone = new Color32(0xCF, 0xCB, 0xC0, 0xFF);
        public static readonly Color Shadow = new Color32(0x8E, 0x8A, 0x83, 0xFF);
        public static readonly Color Moss = new Color32(0x6F, 0x8F, 0x4F, 0xFF);

        public static void Build(Scene scene, StringBuilder log)
        {
            Material mat = TowerMaterial();
            var root = new GameObject("KarstPlaceholder");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.isStatic = true;
            int tris = 0;
            KarstTowerSpec[] towers = KarstTowerMesh.RowingPoolTowers;
            for (int i = 0; i < towers.Length; i++)
            {
                Mesh mesh = TowerMesh(i, towers[i]);
                tris += KarstTowerMesh.TriangleCount;
                var go = new GameObject("KarstTower_" + i);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(towers[i].position.x, RowingPoolLayout.WaterLevel, towers[i].position.y);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                // Placeholder: no shadows, so the low sun's 100+ m tower shadows do not change the evaluated lagoon look.
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                go.isStatic = true; // all static flags, including ReflectionProbeStatic (in the world cubemap)
            }
            log.AppendLine($"karst placeholder: {towers.Length} towers ({tris} tris)");
        }

        /// <summary>
        /// Bake the world reflection and assign it to the water materials. Call after the scene was saved once (the
        /// probe bake needs a saved scene, as the sky reflection bake does).
        /// </summary>
        public static void BuildReflection(Scene scene, StringBuilder log)
        {
            Cubemap cube = BakeWorldReflection(scene);
            float irradianceRef = WaterSurfaceBuilder.ReferenceIrradiance();
            AssignToWater(WaterSurfaceBuilder.MaterialsDir + "/M_Water.mat", cube, irradianceRef);
            AssignToWater(WaterSurfaceBuilder.MaterialsDir + "/M_Water_Opaque.mat", cube, irradianceRef);
            AssetDatabase.SaveAssets();
            log.AppendLine($"karst world reflection {ReflectionPath} ({ReflectionSize}², static world + sky)");
        }

        /// <summary>
        /// Bake the static world + sky into <see cref="ReflectionPath"/> with a temporary probe at <see cref="Capture"/>
        /// (pattern of SkyBuilder.BuildReflection; a baked probe renders only ReflectionProbeStatic objects, so the water
        /// surface, the boat and the paddle are not in it). The sky's cloud drift is frozen during the bake.
        /// </summary>
        public static Cubemap BakeWorldReflection(Scene scene)
        {
            var go = new GameObject("WorldReflectionBake", typeof(ReflectionProbe));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = Capture;
            var rp = go.GetComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.resolution = ReflectionSize;
            rp.hdr = false;
            rp.clearFlags = ReflectionProbeClearFlags.Skybox;
            rp.cullingMask = ~0;
            rp.nearClipPlane = 0.3f;
            rp.farClipPlane = 1000f;
            BuilderUtil.EnsureFolder(WaterSurfaceBuilder.TexturesDir);
            Material sky = RenderSettings.skybox;
            bool hasSpeed = sky != null && sky.HasProperty("_CloudSpeed");
            float speed = hasSpeed ? sky.GetFloat("_CloudSpeed") : 0f;
            bool baked;
            try
            {
                if (hasSpeed)
                {
                    sky.SetFloat("_CloudSpeed", 0f);
                }
                baked = Lightmapping.BakeReflectionProbe(rp, ReflectionPath);
            }
            finally
            {
                if (hasSpeed)
                {
                    sky.SetFloat("_CloudSpeed", speed);
                    EditorUtility.SetDirty(sky);
                }
                Object.DestroyImmediate(go);
            }
            if (!baked)
            {
                throw new System.InvalidOperationException("world reflection bake failed: " + ReflectionPath);
            }
            var importer = AssetImporter.GetAtPath(ReflectionPath) as TextureImporter;
            if (importer != null)
            {
                if (importer.filterMode != FilterMode.Trilinear)
                {
                    importer.filterMode = FilterMode.Trilinear; // fractional roughness mips
                    importer.SaveAndReimport();
                }
                TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings("Android");
                if (!ps.overridden || ps.format != TextureImporterFormat.ASTC_4x4 || ps.maxTextureSize != ReflectionSize)
                {
                    ps.overridden = true;
                    ps.format = TextureImporterFormat.ASTC_4x4;
                    ps.maxTextureSize = ReflectionSize;
                    importer.SetPlatformTextureSettings(ps);
                    importer.SaveAndReimport();
                }
            }
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(ReflectionPath);
            if (cube == null)
            {
                throw new System.InvalidOperationException(ReflectionPath + " did not import as a cubemap.");
            }
            return cube;
        }

        private static void AssignToWater(string path, Cubemap cube, float irradianceRef)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                throw new System.InvalidOperationException(path + " missing: run WaterSurfaceBuilder first.");
            }
            mat.SetTexture("_WorldReflection", cube);
            mat.SetVector("_WorldReflBoxMin", BoxMin);
            mat.SetVector("_WorldReflBoxMax", BoxMax);
            mat.SetVector("_WorldReflCapture", Capture);
            Vector4 iref = mat.GetVector("_IrradianceRef");
            iref.y = irradianceRef; // the light the cubemap was baked under (the shader follows the scene's light from it)
            mat.SetVector("_IrradianceRef", iref);
            mat.SetFloat("_WorldRefl", 1f);
            mat.EnableKeyword("_WATER_WORLD_REFL");
            EditorUtility.SetDirty(mat);
        }

        private static Mesh TowerMesh(int index, KarstTowerSpec spec)
        {
            BuilderUtil.EnsureFolder(MeshDir);
            string path = MeshDir + "/KarstTower_" + index + ".asset";
            KarstTowerMesh.Generate(spec, out Vector3[] vertices, out Vector3[] normals, out Vector2[] uvs, out int[] triangles);
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh();
            }
            mesh.Clear();
            mesh.name = "KarstTower_" + index;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static Material TowerMaterial()
        {
            Material mat = RowingPoolBuilder.LitMaterial("M_KarstPlaceholder", Color.white, 0.85f);
            mat.SetTexture("_BaseMap", TowerTexture());
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// 64 x 128 albedo, u = around the tower, v = height (0 = waterline, 1 = top): limestone with darker vertical rain
        /// streaks, a wet dark band at the waterline, moss on the crown and on a few ledges. Deterministic.
        /// </summary>
        private static Texture2D TowerTexture()
        {
            const int w = 64;
            const int h = 128;
            var rng = new System.Random(77);
            var streak = new float[w];
            for (int i = 0; i < w; i++)
            {
                streak[i] = (float)rng.NextDouble();
            }
            var ledges = new float[4];
            for (int i = 0; i < ledges.Length; i++)
            {
                ledges[i] = 0.25f + 0.55f * (float)rng.NextDouble();
            }
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    // Smooth periodic streak value (neighbours averaged, wraps around the tower).
                    float s = (streak[x] * 2f + streak[(x + 1) % w] + streak[(x + w - 1) % w]) * 0.25f;
                    float dark = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.8f, s)) * (0.35f + 0.65f * (1f - v));
                    // Weathered karst is mostly grey with dark streaks: a pale tower has no contrast against the pale sky,
                    // so its reflection in the water would not read at all.
                    Color c = Color.Lerp(Limestone, Shadow, 0.55f + 0.45f * dark) * (0.78f - 0.22f * dark);
                    c.a = 1f;
                    c = Color.Lerp(c, Shadow * 0.85f, Mathf.Clamp01(1f - v / 0.04f)); // wet band at the waterline
                    // Vegetation: dense on the crown, thinning patches down the upper half.
                    float mossEdge = 0.62f + 0.12f * Mathf.Sin(x * 0.9f + streak[x] * 3f);
                    float moss = Mathf.Clamp01((v - mossEdge) / 0.18f) * 0.9f;
                    foreach (float l in ledges)
                    {
                        moss = Mathf.Max(moss, Mathf.Clamp01(1f - Mathf.Abs(v - l) / 0.012f) * (s > 0.5f ? 1f : 0f));
                    }
                    c = Color.Lerp(c, Moss * 0.7f, moss);
                    c.a = 1f;
                    pixels[y * w + x] = c;
                }
            }
            string dir = Path.GetDirectoryName(TexturePath).Replace('\\', '/');
            BuilderUtil.EnsureFolder(dir);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!(File.Exists(TexturePath) && System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(TexturePath), png)))
            {
                File.WriteAllBytes(TexturePath, png);
            }
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = 128,
                format = TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
            });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }
    }
}
