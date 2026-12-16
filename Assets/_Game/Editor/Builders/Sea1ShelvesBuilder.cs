using System;
using System.Collections.Generic;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Sea1's visual bathymetry. Coordinates are metres in the actual authored level, not screen space.</summary>
    public static class Sea1ShelvesBuilder
    {
        public const string AtlasPath = WaterSurfaceBuilder.TexturesDir + "/T_Sea1Bathymetry.asset";
        public const string SandFilmPath = WaterSurfaceBuilder.TexturesDir + "/T_Sea1SandFilm.asset";
        private const int FilmTexels = 128;
        public const float FilmDepthOffset = .8f;
        public const float FilmDepthRange = 3.2f;
        public const string HomeReflectionPath = WaterSurfaceBuilder.TexturesDir + "/T_Sea1ReflectHome.png";
        public const string KeeperReflectionPath = WaterSurfaceBuilder.TexturesDir + "/T_Sea1ReflectKeeper.png";
        public const string ReferenceAtlasPath=WaterSurfaceBuilder.TexturesDir+"/T_Sea1DawnNewCoastBathymetry.asset";
        public const string ReferenceHomePath=WaterSurfaceBuilder.TexturesDir+"/T_Sea1GiltDawnHome.png";
        public const string ReferenceKeeperPath=WaterSurfaceBuilder.TexturesDir+"/T_Sea1GiltDawnKeeper.png";
        internal const string PreviousReferenceMaterialPath=ReferenceCoastBuilder.MaterialRoot+"/M_Sea1MatteShore.mat";
        public const string ReferenceMaterialPath=ReferenceCoastBuilder.MaterialRoot+"/M_Sea1TransmittedWater.mat";
        public const string GiltAmbientPreset="Sea1GiltWaterIndirect";
        public const string WaterShader = "MyVrGame/Sea1Pelagic";
        public const string MaterialPath = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1Pelagic.mat";
        public const float Extent = 192f;
        public const float Min = -96f;
        public const int Texels = 1024;
        public const float MaxDepth = 26f;
        public const float MaxShoreDistance = 30f;
        private const float Cell = Extent / Texels;
        private const float SeedBand = Cell * 2f;

        public static Vector3 HomeProbe => Sea1Builder.HomeJettyRoot + Sea1Builder.RouteDir * 4.3f + Sea1Builder.RouteLeft * 3.7f + Vector3.up * 0.49f;
        public static Vector3 KeeperProbe => Sea1Builder.JettyTip - Sea1Builder.RouteDir * 2.7f + Vector3.up * 0.42f;

        internal static void ApplyTransmittedOnly(Scene scene)
        {
            var applier=Sea1Builder.InScene<WaterSurfaceApplier>(scene);
            var surface=applier.GetComponentInChildren<MeshRenderer>();
            var matte=AssetDatabase.LoadAssetAtPath<Material>(ReferenceMaterialPath);
            if(matte==null)
            {
                var before=AssetDatabase.LoadAssetAtPath<Material>(PreviousReferenceMaterialPath);
                if(before==null)throw new InvalidOperationException("Missing surveyed Sea1 water material and atlas.");
                matte=new Material(before){name="M_Sea1TransmittedWater"};
                AssetDatabase.CreateAsset(matte,ReferenceMaterialPath);
            }
            Transmitted(matte);
            EditorUtility.SetDirty(matte);
            AssetDatabase.SaveAssetIfDirty(matte);
            surface.sharedMaterial=matte;
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        }

        private static void Transmitted(Material material)
        {
            material.EnableKeyword("_COAST_GOLD_OPTICS"); // keeps the surveyed dawn-depth calibration
            material.EnableKeyword("_COAST_TRANSMISSION");
            material.SetFloat("_TransmissionLift",1f);
            material.DisableKeyword("_COAST_CLASSIC_AMBIENT");
            material.DisableKeyword("_COAST_OPTICS_QA");
            material.SetTexture("_GiltSeaAmbient",null);
            material.SetTexture("_ClassicDawnEnv",null);
            material.SetTexture("_HomeEnv",null);
            material.SetTexture("_KeeperEnv",null);
        }

        public static void Apply(Scene scene, Transform world, StringBuilder log, bool rebuildLighting = false, bool reference = false)
        {
            var applier = Sea1Builder.InScene<WaterSurfaceApplier>(scene);
            var surfaceRenderer = applier.GetComponentInChildren<MeshRenderer>();
            var source = applier.GetComponent<WaterSource>();
            Shader shader = Shader.Find(WaterShader);
            Material stock = AssetDatabase.LoadAssetAtPath<Material>(WaterSurfaceBuilder.MaterialsDir + "/M_Water.mat");
            if (shader == null || stock == null)
            {
                throw new InvalidOperationException("Sea1 Pelagic or the source cascade textures have not imported.");
            }

            string atlasPath=reference?ReferenceAtlasPath:AtlasPath;
            string surfacePath=reference?ReferenceMaterialPath:MaterialPath;
            string homePath=reference?ReferenceHomePath:HomeReflectionPath;
            string keeperPath=reference?ReferenceKeeperPath:KeeperReflectionPath;
            Vector3 homePosition=HomeProbe;
            Vector3 keeperPosition=reference?ReferenceCoastBuilder.KeeperProbe:KeeperProbe;
            Texture2D atlas = BakeBathymetry(world, source.LevelY, log, out Texture2D film, out Vector4 filmRect,atlasPath);
            if (!reference && (rebuildLighting || AssetDatabase.LoadAssetAtPath<Cubemap>(homePath) == null
                || AssetDatabase.LoadAssetAtPath<Cubemap>(keeperPath) == null))
            {
                BakeReflections(scene, world, log,homePath,keeperPath,homePosition,keeperPosition);
            }
            Cubemap home = AssetDatabase.LoadAssetAtPath<Cubemap>(homePath);
            Cubemap keeper = AssetDatabase.LoadAssetAtPath<Cubemap>(keeperPath);
            var dawn=reference?AssetDatabase.LoadAssetAtPath<Material>(CoastalDawnBuilder.WaterMaterial):null;
            if(reference && dawn==null)throw new InvalidOperationException("Missing the original golden-dawn water appearance.");
            // Retain the original open-sea optics; only rebake geometry-dependent contacts and harbour reflections.
            var appearance=dawn!=null?new Material(dawn):new Material(shader);
            appearance.name=reference?"M_Sea1TransmittedWater":"M_Sea1Pelagic";
            appearance.renderQueue=2490;
            appearance.SetTexture("_RippleA", stock.GetTexture("_RippleA"));
            appearance.SetTexture("_RippleB", stock.GetTexture("_RippleB"));
            appearance.SetVector("_RippleAParams", stock.GetVector("_RippleAParams"));
            appearance.SetVector("_RippleBParams", stock.GetVector("_RippleBParams"));
            appearance.SetTexture("_Bathymetry", atlas);
            appearance.SetTexture("_SandFilm", film);
            appearance.SetVector("_SandFilmRect", filmRect);
            appearance.SetTexture("_BedGrain", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Game/Art/Textures/Sea1Slate/SlateGrain1024.jpg"));
            appearance.SetTexture("_HomeEnv", home);
            appearance.SetTexture("_KeeperEnv", keeper);
            appearance.SetVector("_HomeEnvPosition", homePosition);
            appearance.SetVector("_KeeperEnvPosition", keeperPosition);
            appearance.SetVector("_BathymetryRect", new Vector4(Min, Min, 1f / Extent, MaxDepth));
            Vector3 sand = Sea1ShorelineBuilder.SandCentre;
            appearance.SetVector("_SandPocket", new Vector4(sand.x,sand.z,Sea1Builder.RouteDir.x,Sea1Builder.RouteDir.z));
            if(reference)Transmitted(appearance);
            Material saved = AssetDatabase.LoadAssetAtPath<Material>(surfacePath);
            if (saved == null)
            {
                saved = appearance;
                AssetDatabase.CreateAsset(saved, surfacePath);
            }
            else
            {
                EditorUtility.CopySerialized(appearance, saved);
                UnityEngine.Object.DestroyImmediate(appearance);
                EditorUtility.SetDirty(saved);
            }
            surfaceRenderer.sharedMaterial = saved;

            var contact = applier.GetComponent<Sea1WaterOpticalAnchor>();
            if (contact == null)
            {
                contact = applier.gameObject.AddComponent<Sea1WaterOpticalAnchor>();
            }
            contact.SetBoat(Sea1Builder.InScene<MyVrGame.Boat.BoatBody>(scene));
        }

        private static Cubemap BakeIndirectSky(Scene scene,string path)
        {
            var sky=RenderSettings.skybox;
            if(sky==null)throw new InvalidOperationException("Cannot bake ambient without the authored dawn sky.");
            var reduced=new Material(sky);
            try
            {
                // One ambient cube sample that does not bake a second direct glint into the sea.
                // Attenuate the solar aura here only; the visible cloud faces and sun remain unchanged.
                Color disk=reduced.GetColor("_SunDiskColor");disk.a=0f;reduced.SetColor("_SunDiskColor",disk);
                Color sun=reduced.GetColor("_SunColor");sun.a*=.24f;reduced.SetColor("_SunColor",sun);
                reduced.SetFloat("_SunHalo",0f);
                RenderSettings.skybox=reduced;
                return SkyBuilder.BakeSkyReflection(scene,path);
            }
            finally
            {
                RenderSettings.skybox=sky;
                UnityEngine.Object.DestroyImmediate(reduced);
            }
        }

        private static Texture2D BakeBathymetry(Transform world, float level, StringBuilder log,
            out Texture2D film, out Vector4 filmRect,string atlasPath)
        {
            var seed = new byte[Texels * Texels];
            Array.Fill(seed, (byte)255);
            var exposedBed = new float[seed.Length];
            Array.Fill(exposedBed, MaxDepth);
            var sandBed = new float[seed.Length];
            Array.Fill(sandBed,MaxDepth);
            int waterlineCount = 0, rockFaces = 0;
            foreach (MeshFilter mf in world.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = mf.sharedMesh;
                Renderer r = mf.GetComponent<Renderer>();
                if (mesh == null || r == null || !r.enabled || r.bounds.min.y > level || r.bounds.max.y <= level
                    || mf.name.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase)
                    || mf.name.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase)
                    || mf.name.EndsWith("_LOD3", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                bool sand = r.sharedMaterial != null && r.sharedMaterial.shader.name == Sea1ShorelineBuilder.SandShader;
                bool bedRock = sand || (r.sharedMaterial != null && (r.sharedMaterial.shader.name == "MyVrGame/Sea1Slate"
                    || r.sharedMaterial.name == "M_RefCoastBedRock" || r.sharedMaterial.name == "LH_Rock" || r.sharedMaterial.name == "SR_Rock"));
                Vector3[] v = mesh.vertices;
                Matrix4x4 toWorld = mf.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i++)
                {
                    v[i] = toWorld.MultiplyPoint3x4(v[i]);
                }
                int[] tris = mesh.triangles;
                for (int j = 0; j < tris.Length; j += 3)
                {
                    Vector3 a = v[tris[j]], b = v[tris[j + 1]], c = v[tris[j + 2]];
                    bool touchesWater = WaterSurfaceBuilder.TryWaterline(a, b, c, level, out Vector2 x, out Vector2 y);
                    if (bedRock && touchesWater)
                    {
                        WaterSurfaceBuilder.PaintWaterline(seed, Texels, Min, Extent, SeedBand, x, y);
                        waterlineCount++;
                    }
                    if (bedRock && (sand || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) <= level))
                    {
                        RasterBed(sand ? sandBed : exposedBed, a, b, c, level, sand);
                        rockFaces++;
                    }
                }
            }
            if (waterlineCount == 0 || rockFaces == 0)
            {
                throw new InvalidOperationException("No actual Sea1 rock contacts or submerged faces for bathymetry.");
            }

            var dist = new float[seed.Length];
            for (int i = 0; i < dist.Length; i++)
            {
                dist[i] = seed[i] == 255 ? MaxShoreDistance : SeedBand * seed[i] / 255f;
            }
            PropagateShore(dist, Texels, Cell);
            var packed = new Color32[dist.Length];
            Vector3 sandCentre = Sea1ShorelineBuilder.SandCentre;
            int filmX = Mathf.Clamp(Mathf.FloorToInt((sandCentre.x - Min) / Cell) - FilmTexels / 2, 0, Texels - FilmTexels);
            int filmZ = Mathf.Clamp(Mathf.FloorToInt((sandCentre.z - Min) / Cell) - FilmTexels / 2, 0, Texels - FilmTexels);
            var filmPixels = new Color32[FilmTexels * FilmTexels];
            filmRect = new Vector4(Min + filmX * Cell, Min + filmZ * Cell, 1f / (FilmTexels * Cell), FilmDepthRange);
            for (int y = 0; y < Texels; y++)
            {
                float worldZ = Min + (y + 0.5f) * Cell;
                for (int x = 0; x < Texels; x++)
                {
                    float worldX = Min + (x + 0.5f) * Cell;
                    int i = y * Texels + x;
                    var p = new Vector2(worldX, worldZ);
                    float shelfField = Mathf.PerlinNoise(worldX * 0.168f + 43f, worldZ * 0.143f + 51f);
                    float bedding = Mathf.PerlinNoise(worldX * 0.64f - 1f, worldZ * 0.58f + 77f);
                    bool sandOnTop = sandBed[i] < MaxDepth && sandBed[i] <= exposedBed[i] + .095f;
                    float solid = Mathf.Min(sandBed[i],exposedBed[i]);
                    float depth = Depth(p, dist[i], solid, shelfField, bedding);
                    float grainPockets = Mathf.PerlinNoise(worldX * .53f + 81f, worldZ * .64f + 16f);
                    float stone = Mathf.Clamp01(0.56f - dist[i] * 0.032f + (shelfField - .5f) * 1.20f
                        + (grainPockets - .5f) * .45f - Smooth(0.9f, 4.4f, dist[i]) * 0.10f);
                    if (sandOnTop)
                    {
                        stone = Mathf.Lerp(.015f,.065f,grainPockets);
                        // R is signed grade encoded and premultiplied by valid coverage in G. Filtering cannot
                        // interpolate unrelated rock/grain data into the wet/dry height along the sand edge.
                        int fx = x - filmX, fz = y - filmZ;
                        if (fx >= 1 && fx < FilmTexels-1 && fz >= 1 && fz < FilmTexels-1)
                        {
                            byte r = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((sandBed[i] + FilmDepthOffset) / FilmDepthRange));
                            filmPixels[fz * FilmTexels + fx] = new Color32(r,255,0,255);
                        }
                    }
                    else if (exposedBed[i] < 2.3f)
                    {
                        stone = Mathf.Max(stone, 0.82f);
                    }
                    packed[i] = new Color32(EncodeDepth(depth), EncodeDistance(dist[i]),
                        (byte)Mathf.RoundToInt(255f * stone), (byte)Mathf.RoundToInt(255f * bedding));
                }
            }
            var tex = new Texture2D(Texels, Texels, TextureFormat.RGBA32, false, true)
            {
                name = System.IO.Path.GetFileNameWithoutExtension(atlasPath),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels32(packed);
            tex.Apply(false, false);
            Texture2D saved = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
            if (saved == null)
            {
                saved = tex;
                AssetDatabase.CreateAsset(saved, atlasPath);
            }
            else
            {
                EditorUtility.CopySerialized(tex, saved);
                UnityEngine.Object.DestroyImmediate(tex);
                EditorUtility.SetDirty(saved);
            }
            var signedFilm = new Texture2D(FilmTexels, FilmTexels, TextureFormat.RGBA32, false, true)
            {
                name = "T_Sea1SandFilm",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            signedFilm.SetPixels32(filmPixels);
            signedFilm.Apply(false,false);
            film = AssetDatabase.LoadAssetAtPath<Texture2D>(SandFilmPath);
            if (film == null)
            {
                film = signedFilm;
                AssetDatabase.CreateAsset(film,SandFilmPath);
            }
            else
            {
                EditorUtility.CopySerialized(signedFilm,film);
                UnityEngine.Object.DestroyImmediate(signedFilm);
                EditorUtility.SetDirty(film);
            }
            log.AppendLine($"Sea1 bathymetry: {waterlineCount} shoreline segments, {rockFaces} triangles; independent 128² signed-film atlas (visual only).");
            return saved;
        }

        public static byte EncodeDepth(float m) => (byte)Mathf.RoundToInt(Mathf.Sqrt(Mathf.Clamp01(m / MaxDepth)) * 255f);
        public static float DecodeDepth(byte r) => r * r * (MaxDepth / (255f * 255f));
        private static byte EncodeDistance(float m) => (byte)Mathf.RoundToInt(Mathf.Clamp01(m / MaxShoreDistance) * 255f);

        /// <summary>Calibrated coastal profiles: a shelving bay at the home, moderately steep lighthouse, steep stacks.</summary>
        public static float Depth(Vector2 p, float dist, float solid, float bedGroups, float micro)
        {
            Vector2 homeXZ = new Vector2(Sea1Builder.HomeJettyRoot.x, Sea1Builder.HomeJettyRoot.z);
            Vector2 keeperXZ = new Vector2(Sea1Builder.JettyTip.x, Sea1Builder.JettyTip.z);
            float homeCove = 1f - Smooth(9f, 25f, Vector2.Distance(p, homeXZ));
            float keeperCove = 1f - Smooth(5f, 20f, Vector2.Distance(p, keeperXZ));
            float cove = Mathf.Max(homeCove, keeperCove * 0.62f);
            float terrain = 0.13f + dist * Mathf.Lerp(0.45f, 0.185f, cove);
            terrain += (bedGroups - 0.5f) * Mathf.Lerp(0.16f, 1.01f, Smooth(0.8f, 8f, dist));
            // Uneven terraces and depressions instead of a constant-width turquoise stripe.
            terrain += (micro - 0.5f) * Mathf.Lerp(.31f,.81f,cove) * Smooth(0.1f, 4.4f, dist);
            terrain += Smooth(.34f,.76f,micro) * Smooth(.42f,2.3f,dist) * cove * .44f;
            terrain = Mathf.Lerp(terrain, MaxDepth, Smooth(7f + cove * 5f, 23f + cove * 5f, dist + (bedGroups - 0.5f) * 3f));
            return Mathf.Clamp(Mathf.Min(solid, terrain), 0.07f, MaxDepth);
        }

        private static float Smooth(float lo, float hi, float x)
        {
            float t = Mathf.Clamp01((x - lo) / (hi - lo));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Approximate metric distance across the heightfield, seeded by exact segment distances.</summary>
        public static void PropagateShore(float[] d, int n, float m)
        {
            float diag = 1.41421356f * m;
            for (int y = 1; y < n - 1; y++)
            {
                for (int x = 1; x < n - 1; x++)
                {
                    int i = y * n + x;
                    d[i] = Mathf.Min(d[i], Mathf.Min(d[i-1], d[i-n]) + m);
                    d[i] = Mathf.Min(d[i], Mathf.Min(d[i-n-1], d[i-n+1]) + diag);
                }
            }
            for (int y = n - 2; y > 0; y--)
            {
                for (int x = n - 2; x > 0; x--)
                {
                    int i = y * n + x;
                    d[i] = Mathf.Min(d[i], Mathf.Min(d[i+1], d[i+n]) + m);
                    d[i] = Mathf.Min(d[i], Mathf.Min(d[i+n-1], d[i+n+1]) + diag);
                }
            }
        }

        private static void RasterBed(float[] d, Vector3 a, Vector3 b, Vector3 c, float level, bool signedGrade)
        {
            float den = (b.z-c.z) * (a.x-c.x) + (c.x-b.x) * (a.z-c.z);
            if (Mathf.Abs(den) < 0.0001f)
            {
                return;
            }
            float inv = 1f / den;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x,c.x)) - Min) / Cell), 0, Texels - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x,c.x)) - Min) / Cell), 0, Texels - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z,c.z)) - Min) / Cell), 0, Texels - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(b.z,c.z)) - Min) / Cell), 0, Texels - 1);
            for (int z = z0; z <= z1; z++)
            {
                float zz = Min + (z + 0.5f) * Cell - c.z;
                for (int x = x0; x <= x1; x++)
                {
                    float xx = Min + (x + 0.5f) * Cell - c.x;
                    float u = ((b.z-c.z)*xx + (c.x-b.x)*zz) * inv;
                    float v = ((c.z-a.z)*xx + (a.x-c.x)*zz) * inv;
                    float w = 1f - u - v;
                    if (u >= 0f && v >= 0f && w >= 0f)
                    {
                        float depth = level - (a.y * u + b.y * v + c.y * w);
                        if (signedGrade || depth >= 0f)
                        {
                            int i = z * Texels + x;
                            d[i] = Mathf.Min(d[i], signedGrade ? depth : depth + .025f);
                        }
                    }
                }
            }
        }

        public static void BakeLocalHarbours(Scene scene,Transform land,string home,string keeper,StringBuilder log)
            => BakeReflections(scene,land,log,home,keeper);

        private static void BakeReflections(Scene scene, Transform land, StringBuilder log,
            string home=HomeReflectionPath,string keeper=KeeperReflectionPath,Vector3? homePosition=null,Vector3? keeperPosition=null)
        {
            var suppressed = new List<Renderer>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root != land.gameObject)
                {
                    foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                    {
                        SuppressInProbe(r, suppressed);
                    }
                }
            }
            // The water layer and dynamic hull never belong in their own reflection. The wet
            // sand is also not an above-water reflector: its gameplay-dependent shader is
            // unavailable to a static probe, and Unity's error colour leaked into the wash.
            Transform sand = land.Find("Sea1SandPocket");
            if (sand != null)
            {
                SuppressInProbe(sand.GetComponent<Renderer>(), suppressed);
            }
            Material sky = RenderSettings.skybox;
            float oldSpeed = sky != null ? sky.GetFloat("_CloudSpeed") : 0f;
            try
            {
                if (sky != null)
                {
                    sky.SetFloat("_CloudSpeed", 0f);
                }
                Transform referenceCoast=land.Find("ReferenceCoast");
                if(referenceCoast!=null)
                    foreach(string n in new[]{"ReferenceBuoy","ReferenceSail"})
                    {
                        var go=referenceCoast.Find(n);
                        if(go==null)continue;
                        foreach(Renderer r in go.GetComponentsInChildren<Renderer>())SuppressInProbe(r,suppressed);
                    }
                BakeHarbourProbe(scene, homePosition??HomeProbe, home);
                BakeHarbourProbe(scene, keeperPosition??KeeperProbe, keeper);
            }
            finally
            {
                foreach (Renderer r in suppressed)
                {
                    r.enabled = true;
                }
                if (sky != null)
                {
                    sky.SetFloat("_CloudSpeed", oldSpeed);
                }
            }
            log.AppendLine("Sea1 reflection: 2 baked 64px harbour probes, no realtime probe/SSR.");
        }

        private static void SuppressInProbe(Renderer r, List<Renderer> suppressed)
        {
            if (r == null || !r.enabled)
            {
                return;
            }
            r.enabled = false;
            suppressed.Add(r);
        }

        private static void BakeHarbourProbe(Scene scene, Vector3 position, string path)
        {
            var temp = new GameObject("Sea1ReflectionBake", typeof(ReflectionProbe));
            SceneManager.MoveGameObjectToScene(temp, scene);
            temp.transform.position = position;
            ReflectionProbe probe = temp.GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.renderDynamicObjects = true;
            probe.resolution = 64;
            probe.hdr = false;
            probe.nearClipPlane = 0.10f;
            probe.farClipPlane = 105f;
            probe.shadowDistance = 20f;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~0;
            bool success;
            try
            {
                success = Lightmapping.BakeReflectionProbe(probe, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
            if (!success || AssetDatabase.LoadAssetAtPath<Cubemap>(path) == null)
            {
                throw new InvalidOperationException("Sea1 probe bake failed: " + path);
            }
            EnsureNoErrorColour(path);
        }

        private static void EnsureNoErrorColour(string path)
        {
            var pixels = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (!pixels.LoadImage(System.IO.File.ReadAllBytes(path)))
                {
                    throw new InvalidOperationException("Sea1 reflection image cannot be read: " + path);
                }
                int magenta = 0;
                foreach (Color32 c in pixels.GetPixels32())
                {
                    if (c.r > 244 && c.g < 27 && c.b > 235 && ++magenta > 12)
                    {
                        throw new InvalidOperationException("Sea1 reflection contains Unity shader-error pixels: " + path);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
