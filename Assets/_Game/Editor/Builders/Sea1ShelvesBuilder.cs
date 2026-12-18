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
        public const string RockAmplitudePath = WaterSurfaceBuilder.TexturesDir + "/T_Sea1RockAmplitude.asset";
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
        public const string ShowcaseKeyword="_SEA1_SHOWCASE";
        public const string ShowcaseSkyPath=WaterSurfaceBuilder.TexturesDir+"/T_Sea1ShowcaseSky.png";
        public const string ShowcaseHomePath=WaterSurfaceBuilder.TexturesDir+"/T_Sea1ShowcaseHome.png";
        public const string ShowcaseKeeperPath=WaterSurfaceBuilder.TexturesDir+"/T_Sea1ShowcaseKeeper.png";
        public const int ShowcaseHarbourSize=128;
        public const string WaterShader = "MyVrGame/Sea1Pelagic";
        public const string MaterialPath = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1Pelagic.mat";
        public const float Extent = 192f;
        public const float Min = -96f;
        public const int Texels = 1024;
        public const float MaxDepth = 26f;
        public const float MaxShoreDistance = 30f;
        private const float Cell = Extent / Texels;
        // Evaluate true segment distance across the entire foam reach before the coarse propagation.
        private const float SeedBand = Sea1ShowcaseWater.FoamMaxReach + Cell;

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
            Showcase(matte,scene,rebake:false,log:null);
            EditorUtility.SetDirty(matte);
            AssetDatabase.SaveAssetIfDirty(matte);
            surface.sharedMaterial=matte;
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        }

        /// <summary>
        /// Sea1 Showcase water: rebakes the sunless sky and the two 128 px harbour cubes from the current sky and
        /// geometry, then turns on the showcase optics in the production water. Run after any sky or coast change,
        /// as its own Editor command after Sea1LightingBuilder.Bake(): new lightmaps apply on the next Editor tick and
        /// lightmapped stone renders as error colour until then (the cube check then refuses the bake).
        /// </summary>
        public static string RefreshShowcaseWater()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if(!sea.isLoaded)sea=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Sea1Builder.ScenePath,
                UnityEditor.SceneManagement.OpenSceneMode.Single);
            var log=new StringBuilder();
            var world=Array.Find(sea.GetRootGameObjects(),g=>g.name=="World");
            if(world==null)throw new InvalidOperationException("Cannot survey the waterline without the coast.");
            var applier=Sea1Builder.InScene<WaterSurfaceApplier>(sea);
            var atlas=BakeBathymetry(world.transform,applier.GetComponent<WaterSource>().LevelY,log,
                out var film,out var rect,ReferenceAtlasPath);
            var matte=AssetDatabase.LoadAssetAtPath<Material>(ReferenceMaterialPath);
            if(matte==null)throw new InvalidOperationException("Build the Sea1 water surface before its reflections.");
            matte.SetTexture("_Bathymetry",atlas);
            matte.SetTexture("_SandFilm",film);
            matte.SetVector("_SandFilmRect",rect);
            Showcase(matte,sea,rebake:true,log:log);
            var surface=applier.GetComponentInChildren<MeshRenderer>();
            surface.sharedMaterial=matte;
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
            EditorUtility.SetDirty(matte);
            AssetDatabase.SaveAssetIfDirty(matte);
            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sea))
                throw new InvalidOperationException("Could not save Sea1 after the showcase water bake.");
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        private static void Showcase(Material material,Scene scene,bool rebake,StringBuilder log)
        {
            if(rebake || AssetDatabase.LoadAssetAtPath<Cubemap>(ShowcaseSkyPath)==null
               || AssetDatabase.LoadAssetAtPath<Cubemap>(ShowcaseHomePath)==null
               || AssetDatabase.LoadAssetAtPath<Cubemap>(ShowcaseKeeperPath)==null)
            {
                Transform world=null;
                foreach(GameObject root in scene.GetRootGameObjects())
                    if(root.name=="World")world=root.transform;
                if(world==null)throw new InvalidOperationException("Sea1 has no World root for the harbour bake.");
                var bakeLog=log??new StringBuilder();
                Scene previous = SceneManager.GetActiveScene();
                try
                {
                    if (previous != scene && !SceneManager.SetActiveScene(scene))
                        throw new InvalidOperationException("Could not activate the Sea1 sky for its reflection bake.");
                    WithMobileQuality(() => WithSunlessSky(() => BakeReflections(scene, world, bakeLog,
                        ShowcaseHomePath, ShowcaseKeeperPath, HomeProbe, ReferenceCoastBuilder.KeeperProbe,
                        ShowcaseHarbourSize, ShowcaseSkyPath)));
                }
                finally
                {
                    if (previous != scene && previous.isLoaded) SceneManager.SetActiveScene(previous);
                }
                bakeLog.AppendLine("Sea1 Showcase water: sunless sky + 2 harbour cubes ("+ShowcaseHarbourSize+" px).");
            }
            Transmitted(material);
            material.EnableKeyword(ShowcaseKeyword);
            material.SetTexture("_ShowcaseSky",AssetDatabase.LoadAssetAtPath<Cubemap>(ShowcaseSkyPath));
            material.SetTexture("_HomeEnv",AssetDatabase.LoadAssetAtPath<Cubemap>(ShowcaseHomePath));
            material.SetTexture("_KeeperEnv",AssetDatabase.LoadAssetAtPath<Cubemap>(ShowcaseKeeperPath));
            material.SetVector("_HomeEnvPosition",HomeProbe);
            material.SetVector("_KeeperEnvPosition",ReferenceCoastBuilder.KeeperProbe);
            material.SetVector("_ShowcaseReflect",new Vector4(1f,.55f,1f,1f));
        }

        /// <summary>
        /// Runs <paramref name="bake"/> on the Mobile quality level, so reflections are rendered by the Forward
        /// pipeline and materials the Quest uses. Restores the previous level and the Mobile level's MSAA, which URP
        /// writes back on activation.
        /// </summary>
        private static void WithMobileQuality(Action bake)
        {
            int mobile=Array.IndexOf(QualitySettings.names,"Mobile");
            if(mobile<0)throw new InvalidOperationException("No Mobile quality level for the probe bake.");
            int previous=QualitySettings.GetQualityLevel();
            var so=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            int mobileAa=so.FindProperty("m_QualitySettings").GetArrayElementAtIndex(mobile)
                .FindPropertyRelative("antiAliasing").intValue;
            try
            {
                QualitySettings.SetQualityLevel(mobile,true);
                bake();
            }
            finally
            {
                QualitySettings.SetQualityLevel(previous,true);
                so.Update();
                var aa=so.FindProperty("m_QualitySettings").GetArrayElementAtIndex(mobile).FindPropertyRelative("antiAliasing");
                if(aa.intValue!=mobileAa){aa.intValue=mobileAa;so.ApplyModifiedPropertiesWithoutUndo();}
            }
        }

        /// <summary>Runs <paramref name="bake"/> with the sun disk and halo removed from the skybox, so water
        /// reflections never hold a second sun next to the analytic glint.</summary>
        private static void WithSunlessSky(Action bake)
        {
            var sky=RenderSettings.skybox;
            if(sky==null)throw new InvalidOperationException("Cannot bake water reflections without the sky.");
            var reduced=new Material(sky);
            try
            {
                Color disk=reduced.GetColor("_SunDiskColor");disk.a=0f;reduced.SetColor("_SunDiskColor",disk);
                Color sun=reduced.GetColor("_SunColor");sun.a*=.24f;reduced.SetColor("_SunColor",sun);
                reduced.SetFloat("_SunHalo",0f);
                RenderSettings.skybox=reduced;
                bake();
            }
            finally
            {
                RenderSettings.skybox=sky;
                UnityEngine.Object.DestroyImmediate(reduced);
            }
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
            if(reference)
            {
                Showcase(appearance,scene,rebake:false,log:log);
            }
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
            // Keep the sand swash. Only solid shoreline attenuates the swell and short waves.
            var rock = (byte[])seed.Clone();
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
                    || BuilderUtil.IsLodCopy(mf.name))
                {
                    continue;
                }

                bool sand = r.sharedMaterial != null && r.sharedMaterial.shader.name == Sea1ShorelineBuilder.SandShader;
                bool bedRock = sand || (r.sharedMaterial != null && (r.sharedMaterial.shader.name == "MyVrGame/Sea1Slate"
                    || Sea1RockBuilder.IsBedRock(r) || r.sharedMaterial.name == "LH_Rock" || r.sharedMaterial.name == "SR_Rock"));
                if (!bedRock) continue;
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
                    if (touchesWater)
                    {
                        WaterSurfaceBuilder.PaintWaterline(sand ? seed : rock, Texels, Min, Extent, SeedBand, x, y);
                        waterlineCount++;
                    }
                    if (sand || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) <= level)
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
                int nearest = Mathf.Min(seed[i], rock[i]);
                dist[i] = nearest == 255 ? MaxShoreDistance : SeedBand * nearest / 255f;
                // One uncompressed byte per cell. Both samplers bilerp this exact envelope at displaced world XZ.
                float amplitude = Smooth(.45f, 1.95f, SeedBand * rock[i] / 255f);
                rock[i] = (byte)Mathf.RoundToInt(255f * amplitude);
            }
            var driver = Sea1Builder.InScene<Sea1SwellDriver>(world.gameObject.scene);
            driver.SetShore(WaterSurfaceBuilder.SaveWaterline(RockAmplitudePath, rock, Texels, false), Min, 1f / Extent);
            EditorUtility.SetDirty(driver);
            PropagateShore(dist, Texels, Cell);
            bool showcase = atlasPath == ReferenceAtlasPath;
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
                    packed[i] = new Color32(EncodeDepth(depth), showcase ? EncodeShore(dist[i]) : EncodeDistance(dist[i]),
                        (byte)Mathf.RoundToInt(255f * stone), (byte)Mathf.RoundToInt(255f * bedding));
                }
            }
            var tex = new Texture2D(Texels, Texels, TextureFormat.RGBA32, true, true)
            {
                name = System.IO.Path.GetFileNameWithoutExtension(atlasPath),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels32(packed);
            tex.Apply(true, false);
            EditorUtility.CompressTexture(tex, TextureFormat.ASTC_4x4, TextureCompressionQuality.Best);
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
            var signedFilm = new Texture2D(FilmTexels, FilmTexels, TextureFormat.RGBA32, true, true)
            {
                name = "T_Sea1SandFilm",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            signedFilm.SetPixels32(filmPixels);
            signedFilm.Apply(true, false);
            EditorUtility.CompressTexture(signedFilm, TextureFormat.ASTC_4x4, TextureCompressionQuality.Best);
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
        public static byte EncodeShore(float m) => (byte)Mathf.RoundToInt(Mathf.Sqrt(Mathf.Clamp01(m / MaxShoreDistance)) * 255f);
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
            string home=HomeReflectionPath,string keeper=KeeperReflectionPath,Vector3? homePosition=null,Vector3? keeperPosition=null,
            int resolution=64,string skyPath=null)
        {
            var suppressed = new List<Renderer>();
            var retired = new List<GameObject>();
            // Every loaded scene, not only Sea1: the Persistent rig's eye-locked ScreenFader once filled a whole
            // face of each harbour cube with black.
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene loaded = SceneManager.GetSceneAt(s);
                if (!loaded.isLoaded) continue;
                foreach (GameObject root in loaded.GetRootGameObjects())
                {
                    if (root == land.gameObject) continue;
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
                // All three strips have to validate before replacing any previously good reflection.
                var skyPng = skyPath == null ? null : RenderHarbourStrip(scene, Vector3.up * 2f,
                    skyPath, resolution, retired, 0, 1000f);
                var homePng = RenderHarbourStrip(scene, homePosition ?? HomeProbe, home, resolution, retired);
                var keeperPng = RenderHarbourStrip(scene, keeperPosition ?? KeeperProbe, keeper, resolution, retired);
                if (skyPng != null) ImportReflection(skyPath, skyPng);
                ImportReflection(home, homePng);
                ImportReflection(keeper, keeperPng);
            }
            finally
            {
                foreach (GameObject go in retired)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
                foreach (Renderer r in suppressed)
                {
                    r.enabled = true;
                }
                if (sky != null)
                {
                    sky.SetFloat("_CloudSpeed", oldSpeed);
                }
            }
            log.AppendLine($"Sea1 reflection: 2 baked {resolution}px harbour probes, no realtime probe/SSR.");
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

        private static byte[] RenderHarbourStrip(Scene scene, Vector3 position, string path, int resolution,
            List<GameObject> retired, int cullingMask = ~0, float far = 105f)
        {
            var go = new GameObject("Sea1ReflectionCamera", typeof(Camera));
            retired.Add(go);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = position;
            var cam = go.GetComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 90f;
            cam.aspect = 1f;
            cam.nearClipPlane = 0.10f;
            cam.farClipPlane = far;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = cullingMask;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            var rt = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var face = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
            var strip = new Texture2D(resolution * 6, resolution, TextureFormat.RGB24, false);
            // Cube face order and orientation of Unity's horizontal strip: +X, -X, +Y, -Y, +Z, -Z.
            var views = new[]
            {
                (Vector3.right, Vector3.up), (Vector3.left, Vector3.up), (Vector3.up, Vector3.back),
                (Vector3.down, Vector3.forward), (Vector3.forward, Vector3.up), (Vector3.back, Vector3.up)
            };
            var previous = RenderTexture.active;
            // A variant not yet compiled renders as a placeholder; compile synchronously for these captures.
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (!RenderPipeline.SupportsRenderRequest(cam, request))
                    throw new InvalidOperationException("URP refuses a single-camera request for the harbour cube.");
                for (int attempt = 1; ; attempt++)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        go.transform.rotation = Quaternion.LookRotation(views[i].Item1, views[i].Item2);
                        RenderPipeline.SubmitRenderRequest(cam, request);
                        RenderTexture.active = rt;
                        face.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0, false);
                        face.Apply(false);
                        strip.SetPixels32(i * resolution, 0, resolution, resolution, face.GetPixels32());
                    }
                    strip.Apply(false);
                    string fault = BuilderUtil.CubeFault(strip);
                    if (fault == null) return strip.EncodeToPNG();
                    if (attempt == 3)
                    {
                        // Keep the rejected pixels outside Assets for diagnosis. Never import a broken cube.
                        string rejected = System.IO.Path.Combine("Temp", System.IO.Path.GetFileName(path));
                        System.IO.File.WriteAllBytes(rejected, strip.EncodeToPNG());
                        throw new InvalidOperationException(fault + " Rejected " + path + ", inspect " + rejected);
                    }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                RenderTexture.active = previous;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(face);
                UnityEngine.Object.DestroyImmediate(strip);
            }
        }

        private static void ImportReflection(string path, byte[] png)
        {
            System.IO.File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool changed = settings.textureShape != TextureImporterShape.TextureCube
                    || settings.cubemapConvolution != TextureImporterCubemapConvolution.Specular || !settings.mipmapEnabled
                    || settings.generateCubemap != TextureImporterGenerateCubemap.AutoCubemap || !settings.seamlessCubemap;
                if (changed)
                {
                    settings.textureShape = TextureImporterShape.TextureCube;
                    settings.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
                    settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                    settings.seamlessCubemap = true;
                    settings.mipmapEnabled = true;
                    settings.sRGBTexture = true;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }
            if (AssetDatabase.LoadAssetAtPath<Cubemap>(path) == null)
                throw new InvalidOperationException("Sea1 harbour cube did not import as a cubemap: " + path);
        }

    }
}
