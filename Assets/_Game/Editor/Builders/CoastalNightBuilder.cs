using System;
using System.Collections.Generic;
using System.Text;
using MyVrGame.Environment;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Local moonlighting for the crossing and gallery. Keeps the Intro sunset and all day art assets.</summary>
    public static class CoastalNightBuilder
    {
        public const string SeaPreset="Sea1MoonlitCoast";
        public const string GalleryPreset="LampGalleryMoonlit";
        public const float GalleryMoonAzimuth=270f; // same world ray that the gallery mirror has always used
        public const float LighthouseYaw=Sea1Builder.StartYaw+180f;
        public const float SeaMoonAzimuth=GalleryMoonAzimuth+LighthouseYaw-360f;
        public const float MoonElevation=20f;
        public const string Materials=WaterSurfaceBuilder.MaterialsDir+"/Moonlit";
        public const string HomeCube=WaterSurfaceBuilder.TexturesDir+"/T_Sea1MoonHome.png";
        public const string KeeperCube=WaterSurfaceBuilder.TexturesDir+"/T_Sea1MoonKeeper.png";

        public static string RefreshSea()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if(!sea.IsValid()||!sea.isLoaded)
                sea=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Single);
            foreach(GameObject root in sea.GetRootGameObjects())
            {
                if(root.name!="World")continue;
                var log=new StringBuilder();
                ApplySea(sea,root.transform,log);
                if(!EditorSceneManager.SaveScene(sea))throw new InvalidOperationException("Could not save the moonlit Sea1.");
                AssetDatabase.SaveAssets();
                return log.ToString();
            }
            throw new InvalidOperationException("No Sea1 world.");
        }

        public static EnvironmentState Values(bool gallery)
        {
            // Moon direction in gallery-local and Sea1 frames. Procedural relit clouds (not a photo
            // containing a painted daylight sun); same small disk used in the baked reflections.
            var s=TimeOfDayBuilder.Values(TimeOfDayBuilder.Night);
            s.SunElevation=MoonElevation;
            s.SunAzimuth=gallery?GalleryMoonAzimuth:SeaMoonAzimuth;
            s.SunLightColor=new Color32(180,206,250,255);
            s.SunIntensity=gallery?.37f:.48f;
            s.ShadowStrength=.67f;
            s.SkyTop=new Color32(18,26,52,255);
            s.SkyHorizon=new Color32(54,70,104,255);
            s.SkyBelowHorizon=new Color32(23,34,60,255);
            s.HorizonSharpness=2.05f;
            s.SunGlowColor=new Color32(137,169,224,255);
            s.SunGlow=.17f;s.SunGlowSize=31f;s.SunHalo=.31f;
            s.SunDiskColor=new Color32(217,230,248,255);
            s.SunDisk=.94f;s.SunDiskSize=.83f;
            s.CloudLit=new Color32(74,90,128,255);s.CloudShade=new Color32(24,33,60,255);
            s.CloudCoverage=.26f;s.CloudOpacity=.52f;s.CloudSilver=.49f;s.CloudFade=.17f;
            s.CloudYaw=197f;s.CloudPhoto=0f;
            s.Stars=.96f;s.StarDome=0f;s.MoonDisc=0f;
            // Strong enough to read a rail and tool in VR; substantially cooler than the old baked gallery.
            s.AmbientSky=gallery?new Color32(119,137,171,255):new Color32(129,151,192,255);
            s.AmbientEquator=gallery?new Color32(90,107,140,255):new Color32(94,113,150,255);
            s.AmbientGround=gallery?new Color32(33,40,57,255):new Color32(39,54,77,255);
            s.FogStart=gallery?75f:57f;s.FogEnd=gallery?390f:290f;
            return s;
        }

        public static void ApplySea(Scene scene,Transform world,StringBuilder log)
        {
            Light moon=NamedSun(scene);
            InstallSky(scene,moon,false,log);
            InstallLandVariants(world);
            var birds=world.GetComponentInChildren<Sea1Wildlife>(true);
            if(birds!=null)
            {
                Material gull=AssetDatabase.LoadAssetAtPath<Material>(Sea1WildlifeBuilder.MaterialPath);
                BuilderUtil.SetRef(birds,"gullMaterial",Variant("M_Sea1GullMoon",gull));
            }
            AddMooringLights(world);
            // Let both reflection cubes see the night coastline, not the old day palette or the water being shaded.
            if(AssetDatabase.LoadAssetAtPath<Cubemap>(HomeCube)==null ||
               AssetDatabase.LoadAssetAtPath<Cubemap>(KeeperCube)==null)
                Sea1ShelvesBuilder.BakeLocalHarbours(scene,world,HomeCube,KeeperCube,log);
            var stock=AssetDatabase.LoadAssetAtPath<Material>(Sea1ShelvesBuilder.MaterialPath);
            Material water=Variant("M_Sea1PelagicMoon",stock);
            water.SetTexture("_HomeEnv",AssetDatabase.LoadAssetAtPath<Cubemap>(HomeCube));
            water.SetTexture("_KeeperEnv",AssetDatabase.LoadAssetAtPath<Cubemap>(KeeperCube));
            var surface=Sea1Builder.InScene<WaterSurfaceApplier>(scene).GetComponentInChildren<MeshRenderer>();
            surface.sharedMaterial=water;
            EditorUtility.SetDirty(water);
            log.AppendLine("Sea1: moon materials and matching sky + 2 local probes. Unlit tower retained, two small dock markers.");
        }

        public static void ApplyGallerySky(Scene scene,Transform present,StringBuilder log)
        {
            Light moon=present.Find("Sun").GetComponent<Light>();
            InstallSky(scene,moon,true,log);
            ClearArchivedGalleryBake(scene,present,moon);
            log.AppendLine("LampRoom: disconnected archived daylight illumination; existing west-window mirror vector unchanged.");
        }

        internal static void ClearArchivedGalleryBake(Scene scene,Transform present,Light light)
        {
            // Do not attach an old gallery automatic bake to any authored coastal lighting preset.
            var old=Lightmapping.GetLightingDataAssetForScene(scene);
            if(old!=null)Lightmapping.SetLightingDataAssetForScene(scene,null);
            foreach(MeshRenderer r in present.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.lightmapIndex>=0 && r.lightmapIndex<65534)
                {
                    r.lightmapIndex=-1;
                    r.receiveGI=ReceiveGI.LightProbes;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            }
            light.lightmapBakeType=LightmapBakeType.Realtime;
            var fill=present.Find("Fill")?.GetComponent<Light>();
            if(fill!=null)fill.lightmapBakeType=LightmapBakeType.Realtime;
        }

        private static void InstallSky(Scene scene,Light moon,bool gallery,StringBuilder log)
        {
            InstallLocalSky(scene,moon,gallery?GalleryPreset:SeaPreset,Materials,Values(gallery),log);
        }

        internal static void InstallLocalSky(Scene scene,Light light,string name,string materials,in EnvironmentState state,StringBuilder log,
            bool refreshReflection=false)
        {
            var p=BuilderUtil.LoadOrCreate<TimeOfDayPreset>(TimeOfDayBuilder.PresetPath(name));
            p.SetValues(state);
            p.SetCloudSky(null);
            string skyPath=materials+"/M_"+name+"Sky.mat";
            BuilderUtil.EnsureFolder(materials);
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(sky==null)
            {
                Material template=AssetDatabase.LoadAssetAtPath<Material>(SkyBuilder.SkyMaterialPath);
                if(template==null)throw new InvalidOperationException("Missing procedural sky template.");
                sky=new Material(template){name="M_"+name+"Sky"};
                AssetDatabase.CreateAsset(sky,skyPath);
            }
            if (name==ReferenceCoastBuilder.SeaPreset || name==ReferenceCoastBuilder.GalleryPreset)
                sky.SetTexture("_CloudMask",ChapterAssetsBuilder.Load<Cubemap>(Sea1SkyBuilder.MaskPath));
            var applier=light.GetComponent<EnvironmentApplier>();
            if(applier==null)applier=light.gameObject.AddComponent<EnvironmentApplier>();
            applier.SetNightSky(null);
            applier.Configure(p,light,sky);
            EnvironmentWriter.WriteSky(sky,state);
            EnvironmentWriter.WriteSun(light,state);
            SceneManager.SetActiveScene(scene);
            string reflection=SkyBuilder.ReflectionPath(name);
            var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(reflection);
            EnvironmentWriter.WriteRenderSettings(state,sky,light,cube);
            if(cube==null || refreshReflection)cube=SkyBuilder.BakeSkyReflection(scene,reflection);
            p.SetReflection(cube);
            applier.ApplyNow();
            EditorUtility.SetDirty(p);
            EditorUtility.SetDirty(sky);
            log.AppendLine($"local sky {name}: azimuth {state.SunAzimuth:F0}, elevation {state.SunElevation:F1}, matching offline 128px sky reflection.");
        }

        internal static Light NamedSun(Scene scene)
        {
            foreach(GameObject root in scene.GetRootGameObjects())
                if(root.name=="Sun" && root.TryGetComponent(out Light light))return light;
            throw new InvalidOperationException("No Sea1 directional light");
        }

        private static void InstallLandVariants(Transform world)
        {
            var cache=new Dictionary<Material,Material>();
            foreach(var r in world.GetComponentsInChildren<Renderer>(true))
            {
                bool changed=false;
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var stock=mats[i];
                    if(stock==null||stock.name.EndsWith("Moon",StringComparison.Ordinal))continue;
                    string id=stock.shader.name;
                    if(id!="MyVrGame/Sea1Slate" && id!="MyVrGame/Sea1Sand")continue;
                    if(!cache.TryGetValue(stock,out Material m))
                    {
                        m=Variant(stock.name+"Moon",stock);
                        cache.Add(stock,m);
                    }
                    mats[i]=m;changed=true;
                }
                if(changed)
                {
                    r.sharedMaterials=mats;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            }
        }

        private static Material Variant(string name,Material stock)
        {
            if(stock==null)throw new ArgumentNullException(nameof(stock));
            string path=Materials+"/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(stock){name=name};
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetFloat("_CoastalMoon",1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddMooringLights(Transform world)
        {
            var old=world.Find("MoonlitMooringMarkers");
            if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var markers=new GameObject("MoonlitMooringMarkers").transform;
            markers.SetParent(world,false);
            Material amber=AssetDatabase.LoadAssetAtPath<Material>(Materials+"/M_MooringGlass.mat");
            if(amber==null)
            {
                amber=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="M_MooringGlass"};
                amber.SetColor("_BaseColor",new Color(.74f,.46f,.21f));
                AssetDatabase.CreateAsset(amber,Materials+"/M_MooringGlass.mat");
            }
            Material shell=AssetDatabase.LoadAssetAtPath<Material>(Materials+"/M_MooringIron.mat");
            if(shell==null)
            {
                shell=new Material(Shader.Find("Universal Render Pipeline/Simple Lit")){name="M_MooringIron"};
                shell.SetColor("_BaseColor",new Color(.16f,.145f,.119f));
                shell.SetFloat("_Smoothness",.23f);
                AssetDatabase.CreateAsset(shell,Materials+"/M_MooringIron.mat");
            }
            foreach(string name in new[]{"HomeJetty","Jetty"})
            {
                var dock=world.Find(name);
                if(dock==null)continue;
                var post=new GameObject(name+" mooring lantern").transform;
                post.SetParent(markers,false);
                post.SetPositionAndRotation(dock.TransformPoint(-.78f,.55f,.39f),dock.rotation);
                Shape(post,"Stanchion",PrimitiveType.Cube,new Vector3(0,.15f,0),new Vector3(.088f,.30f,.088f),shell);
                Shape(post,"Frosted amber",PrimitiveType.Cylinder,new Vector3(0,.36f,0),new Vector3(.16f,.062f,.16f),amber);
                Shape(post,"Cap",PrimitiveType.Cylinder,new Vector3(0,.44f,0),new Vector3(.18f,.019f,.18f),shell);
                var pool=new GameObject("Soft landing pool");
                pool.transform.SetParent(post,false);
                pool.transform.localPosition=new Vector3(0,.37f,0);
                var l=pool.AddComponent<Light>();
                l.type=LightType.Point;l.shadows=LightShadows.None;
                l.color=new Color32(255,190,121,255);
                l.range=2.22f;l.intensity=.44f;
            }
        }

        private static void Shape(Transform parent,string name,PrimitiveType primitive,Vector3 p,Vector3 scale,Material m)
        {
            var go=GameObject.CreatePrimitive(primitive);
            go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=p;go.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var r=go.GetComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;r.sharedMaterial=m;
        }
    }
}
