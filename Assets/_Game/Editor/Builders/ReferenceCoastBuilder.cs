using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Environment;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Scene-local reference composition. Authored meshes sit around, not on, the original gameplay route.</summary>
    public static class ReferenceCoastBuilder
    {
        public const string ArtRoot=SceneBuilder.CodeRoot+"/Art/Models/ReferenceCoast";
        public const string MaterialRoot=WaterSurfaceBuilder.MaterialsDir+"/ReferenceCoast";
        public const string SeaPreset="Sea1GiltDawn", GalleryPreset="LampGalleryGiltDawn";
        public const string TextureRoot=WaterSurfaceBuilder.TexturesDir;
        public const float SkyWorldAzimuth=22.5f, TowerWorldYaw=112.5f;
        public const float GalleryAzimuth=270f, SunElevation=12.5f;

        public static Vector3 Route(float along,float right,float y=0f)
            => Sea1Builder.Start+Sea1Builder.RouteDir*along-Sea1Builder.RouteLeft*right+Vector3.up*y;
        static readonly Vector3 VillageScale=new(.86f,1.05f,.96f);
        static readonly Vector3 KeeperScale=new(1.18f,1.61f,1.19f);
        public static Vector3 Hamlet=>Route(28.6f,-37.4f);
        public static Vector3 Arch=>Route(46f,-38.7f);
        public static Vector3 Keeper=>Route(85f,34.6f);
        public static Vector3 Horizon=>Route(178f,7f);
        public static Vector3 KeeperProbe=>Route(88f,12.7f,.55f);
        public static Vector3 Buoy=>Route(33f,5.1f);

        public static string Refresh()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if(!sea.isLoaded)sea=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Single);
            var world=FindRoot(sea,"World");
            var log=new StringBuilder();
            Install(sea,world.transform,log);
            Sea1ShelvesBuilder.ApplyTransmittedOnly(sea);
            Sea1WildlifeBuilder.Install(sea,world.transform,log);
            if(!EditorSceneManager.SaveScene(sea))throw new InvalidOperationException("Could not save reference Sea1.");
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        public static string RefreshOptics(bool rebake=true)
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if(!sea.isLoaded)sea=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Single);
            if(FindRoot(sea,"World").transform.Find("ReferenceCoast")==null)
                throw new InvalidOperationException("Author the reference coast before baking its optics.");
            var log=new StringBuilder();
            ApplyWaterAndSky(sea,FindRoot(sea,"World").transform,log,rebake);
            if(!EditorSceneManager.SaveScene(sea))throw new InvalidOperationException("Could not save the reference optics.");
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        public static void Install(Scene scene,Transform world,StringBuilder log)
        {
            BuilderUtil.EnsureFolder(ArtRoot);
            BuilderUtil.EnsureFolder(MaterialRoot);
            Transform detail=Replace(world,"ReferenceCoast");
            // Keep the original bearing/docking components and colliders. The new architecture is scene-local;
            // the red lighthouse lantern is deliberately dark so the chapter's real light still has a purpose.
            var earlier=world.Find("Beacon_Lighthouse");
            if(earlier!=null)
                foreach(var r in earlier.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled=false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            foreach(string name in new[]{"KeeperIslandApron","KeeperTerrace","KeeperSeawardShelf","KeeperSplitStack"})
            {
                var old=world.Find("CoastDressing/"+name);
                if(old!=null)old.gameObject.SetActive(false);
            }
            var home=world.Find("MoonlitMooringMarkers");
            if(home!=null)Object.DestroyImmediate(home.gameObject);

            Part(detail,"Ch1RefHamlet","Working fishing hamlet",Hamlet,Sea1Builder.StartYaw-7f,VillageScale,log);
            var arch=Part(detail,"Ch1RefArch","Conifer headland and open arch",Arch,Sea1Builder.StartYaw,
                Vector3.one,log);
            var island=Part(detail,"Ch1RefKeeperIsland","Keeper headland",Keeper,Sea1Builder.StartYaw,
                KeeperScale,log);
            // Island and tower share the exported tower foundation coordinates. The coast orientation remains
            // the route frame; its panoramic lamp-room reference frame independently maps to TowerWorldYaw.
            Part(detail,"Ch1RefKeeperTower","Ivory lighthouse and keeper cottage",Keeper,Sea1Builder.StartYaw,
                KeeperScale,log);
            AddShoreCollision(arch.transform);
            AddShoreCollision(island.transform);
            InstallGroundcover(detail,arch.transform,island.transform,log);
            Part(detail,"Ch1RefHorizon","Three coastal horizon layers",Horizon,Sea1Builder.StartYaw,
                Vector3.one,log,true);
            Part(detail,"Ch1RefBuoy",Sea1RockBuilder.BuoyName,Buoy,25f,Vector3.one,log,true);
            Part(detail,"Ch1RefSail","ReferenceSail",Route(141f,-6.4f),Sea1Builder.StartYaw+57f,
                Vector3.one,log,true);
            InstallFloats(detail,Sea1Builder.InScene<WaterSource>(scene));
            Transform jetty=world.Find("Jetty");
            DressPier(detail,jetty,island.transform);
            MarineWoodFinishBuilder.DressDock(jetty);
            MarineWoodFinishBuilder.DressDock(world.Find("HomeJetty"));
            InstallBoatCollision(world);
            RestoreBoatVisual(scene,log);
            log.AppendLine("Reference coast: terrain and hamlet frame the original open navigation lane; buoy and sail follow the water with kinematic collision proxies.");
        }

        private static void InstallFloats(Transform coast,WaterSource source)
        {
            coast.Find(Sea1RockBuilder.BuoyName).gameObject.AddComponent<ReferenceCoastFloat>()
                .Configure(source,0f,.73f,coast.right*.16f);
            coast.Find("ReferenceSail").gameObject.AddComponent<ReferenceCoastFloat>()
                .Configure(source,-.15f,.24f,coast.TransformDirection(Sea1Builder.RouteDir*6f-Sea1Builder.RouteLeft*3.2f));
        }

        private static void InstallGroundcover(Transform detail,Transform arch,Transform keeper,StringBuilder log)
        {
            var left=Part(detail,"Ch1RefArchGroundcover","Arch coastal meadow",Arch,Sea1Builder.StartYaw,
                Vector3.one,log,true);
            var right=Part(detail,"Ch1RefKeeperGroundcover","Keeper coastal meadow",Keeper,Sea1Builder.StartYaw,
                KeeperScale,log,true);
            MatchSurfaceLod(arch.GetComponent<LODGroup>(),left.GetComponent<LODGroup>(),.26f);
            MatchSurfaceLod(keeper.GetComponent<LODGroup>(),right.GetComponent<LODGroup>(),.46f);
        }

        private static void MatchSurfaceLod(LODGroup ground,LODGroup sod,float nearThreshold)
        {
            var a=ground.GetLODs();
            var b=sod.GetLODs();
            if(a.Length!=b.Length)throw new InvalidOperationException("The meadow needs exactly the rock's LOD tiers.");
            for(int i=0;i<a.Length;i++)
            {
                var combined=new List<Renderer>(a[i].renderers);
                combined.AddRange(b[i].renderers);
                a[i].renderers=combined.ToArray();
            }
            a[0].screenRelativeTransitionHeight=nearThreshold;
            ground.SetLODs(a);
            Object.DestroyImmediate(sod);
            // Keep the surveyed rock group bounds/reference point; the grass fits its matching triangles.
        }

        public static void ApplyWaterAndSky(Scene scene,Transform world,StringBuilder log,bool rebake)
        {
            Light sunlight=CoastalNightBuilder.NamedSun(scene);
            CoastalNightBuilder.InstallLocalSky(scene,sunlight,SeaPreset,MaterialRoot,Values(false),log);
            Sea1ShelvesBuilder.Apply(scene,world,log,rebake,true);
        }

        public static void ApplyGallery(Scene scene,Transform present,StringBuilder log,bool rebake=false)
        {
            var sun=present.Find("Sun").GetComponent<Light>();
            CoastalNightBuilder.InstallLocalSky(scene,sun,GalleryPreset,MaterialRoot,Values(true),log,rebake);
            CoastalNightBuilder.ClearArchivedGalleryBake(scene,present,sun);
            var sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool loaded=sea.isLoaded;
            if(!loaded)sea=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Additive);
            try
            {
                var world=FindRoot(sea,"World").transform;
                var tower=world.Find("ReferenceCoast/Ivory lighthouse and keeper cottage");
                if(!tower)throw new InvalidOperationException("Sea1 is missing its keeper tower.");
                var windows=Replace(present,"Reference coastline through glass");
                // The shaft is off centre in the FBX. Keep the playable sill-to-sea height for the ship sightline.
                var axis=tower.TransformPoint(new Vector3(.8f,0f,1.8f));
                windows.rotation=Quaternion.Euler(0,-TowerWorldYaw,0);
                windows.position=Vector3.up*LampRoomBuilder.SeaY-windows.rotation*axis;
                CopyCoast(world,tower,windows,log);
                // Keep wind, ripples and scenic drift on the same clock without a second wave mesh or boat anchor.
                var clock=new GameObject("Gallery water clock");
                clock.transform.SetParent(windows,false);
                var source=clock.AddComponent<WaterSource>();
                var water=new SerializedObject(source);
                water.FindProperty("levelY").floatValue=LampRoomBuilder.SeaY;
                water.ApplyModifiedPropertiesWithoutUndo();
                clock.AddComponent<WaterSurfaceApplier>();
                InstallFloats(windows.Find("World/ReferenceCoast"),source);
                var sky=sun.GetComponent<EnvironmentApplier>();
                BuilderUtil.SetRef(sky,"coastFrame",windows);
                sky.ApplyNow();
            }
            finally
            {
                if(!loaded)EditorSceneManager.CloseScene(sea,true);
            }
        }

        // A render-only snapshot of the far tier. Copy the transform chain so rotated, non-uniform scales survive.
        private static void CopyCoast(Transform world,Transform tower,Transform windows,StringBuilder log)
        {
            var hidden=new HashSet<Renderer>();
            foreach(var group in world.GetComponentsInChildren<LODGroup>())
            {
                var tiers=group.GetLODs();
                for(int i=0;i<tiers.Length-1;i++)hidden.UnionWith(tiers[i].renderers);
                if(tiers.Length>0)hidden.ExceptWith(tiers[tiers.Length-1].renderers);
            }
            var copies=new Dictionary<Transform,Transform>();
            Transform Copy(Transform source)
            {
                if(copies.TryGetValue(source,out var existing))return existing;
                var parent=source==world?windows:Copy(source.parent);
                var t=new GameObject(source.name).transform;
                t.SetParent(parent,false);
                t.localPosition=source.localPosition;
                t.localRotation=source.localRotation;
                t.localScale=source.localScale;
                copies.Add(source,t);
                return t;
            }
            var tufts=world.Find(Sea1GroundCoverBuilder.RootName);
            int count=0;
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled || hidden.Contains(r) || r.transform.IsChildOf(tower))continue;
                // The close-range grass cells are beyond their Sea1 cull distance. Retain the meadow and trees.
                if(tufts && r.transform.IsChildOf(tufts))continue;
                var mesh=r.GetComponent<MeshFilter>()?.sharedMesh;
                if(!mesh)continue;
                var go=Copy(r.transform).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var visual=go.AddComponent<MeshRenderer>();
                visual.sharedMaterials=r.sharedMaterials;
                visual.shadowCastingMode=ShadowCastingMode.Off;
                visual.reflectionProbeUsage=ReflectionProbeUsage.Off;
                visual.lightProbeUsage=LightProbeUsage.Off;
                count++;
            }
            log.AppendLine($"Gallery: {count} shared Sea1 meshes in the tower frame.");
        }

        // Limited production refresh, without reauthoring islands, the wave surface, or the LampRoom.
        public static string RefreshSea1LightAndWaterFinish()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if(!sea.isLoaded)sea=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Single);
            var sunlight=CoastalNightBuilder.NamedSun(sea);
            var log=new StringBuilder();
            CoastalNightBuilder.InstallLocalSky(sea,sunlight,SeaPreset,MaterialRoot,Values(false),log);
            Sea1ShelvesBuilder.ApplyTransmittedOnly(sea);
            if(!EditorSceneManager.SaveScene(sea))
                throw new InvalidOperationException("Could not save the measured light and water finish.");
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        public static EnvironmentState Values(bool gallery)
        {
            var s=CoastalDawnBuilder.Values(gallery);
            s.SunElevation=SunElevation;
            s.SunAzimuth=gallery?GalleryAzimuth:SkyWorldAzimuth;
            s.SunLightColor=new Color32(255,210,141,255);
            s.SunIntensity=1.52f;
            s.ShadowStrength=.90f;
            s.CoastalGrade=1f;
            s.SkyTop=new Color32(128,146,200,255); // Showcase: blue-violet toward sky lavender #B9A9D3, not cyan
            s.SkyHorizon=new Color32(232,200,157,255);
            s.SkyBelowHorizon=new Color32(76,113,144,255);
            s.HorizonSharpness=2.76f;
            s.SunGlowColor=new Color32(255,187,80,255);
            s.SunGlow=.58f;s.SunGlowSize=14.8f;s.SunHalo=.41f;
            s.SunDiskColor=new Color32(255,239,172,255);
            s.SunDisk=1.02f;s.SunDiskSize=1.10f;
            s.AntiSunColor=new Color32(185,169,211,255);s.AntiSun=.40f; // sky lavender #B9A9D3 opposite the sun
            s.CloudLit=new Color32(255,214,151,255);
            s.CloudShade=new Color32(124,132,170,255); // warmer, lavender-grey undersides
            s.CloudCoverage=.38f;s.CloudOpacity=.67f;s.CloudFade=.092f;s.CloudSilver=.33f;
            s.CloudYaw=154.5f-(gallery?TowerWorldYaw:0f);
            s.CloudPhoto=0f;
            // Keep lavender sky fill above the warm key and cool reflected sea light underneath.
            s.AmbientSky=new Color32(177,198,233,255);
            s.AmbientEquator=new Color32(162,179,194,255);
            s.AmbientGround=new Color32(106,136,137,255);
            s.FogStart=53f;
            s.FogEnd=311f;
            return s;
        }

        private static void RestoreBoatVisual(Scene scene,StringBuilder log)
        {
            var boat=Sea1Builder.InScene<BoatBody>(scene).transform;
            var visual=boat.Find("Visual");
            if(visual==null)throw new InvalidOperationException("Missing shared rowboat art.");
            var trim=visual.Find("Reference bow trim");
            if(trim!=null)Object.DestroyImmediate(trim.gameObject);

            int restored=Sea1OriginalHullBuilder.Restore(visual);
            log.AppendLine($"Sea1: weathered hull on {restored} material slots. The player carries the radio.");
        }

        internal static GameObject ImportModel(string file, bool lightmapUVs=false, bool readable=true)
        {
            string path=ArtRoot+"/"+file+".fbx";
            Quest3ArtBuilder.CopyIfChanged(Directory.GetParent(Application.dataPath).FullName,
                "Art/models/export/"+file+".fbx",path);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            if(importer.isReadable!=readable || (lightmapUVs && !importer.generateSecondaryUV))
            {
                importer.isReadable=readable;
                if(lightmapUVs) importer.generateSecondaryUV=true;
                importer.SaveAndReimport();
            }
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(asset==null)throw new InvalidOperationException("Missing authored reference FBX "+file);
            return asset;
        }

        private static GameObject Part(Transform parent,string file,string name,Vector3 position,float yaw,Vector3 scale,
            StringBuilder log,bool noShadow=false)
        {
            var asset=ImportModel(file);
            var go=Object.Instantiate(asset,parent,false);
            go.name=name;go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);go.transform.localScale=scale;
            foreach(LODGroup inherited in go.GetComponentsInChildren<LODGroup>(true))Object.DestroyImmediate(inherited);
            var near=new List<Renderer>();var far=new List<Renderer>();int nearTris=0,farTris=0;
            foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m=r.GetComponent<MeshFilter>()?.sharedMesh;
                if(m==null)continue;
                int lod=r.name.EndsWith("_LOD1",StringComparison.OrdinalIgnoreCase)?1:0;
                if(m.colors.Length!=m.vertexCount)
                    throw new InvalidOperationException("Missing original vertex finish in "+r.name);
                var mats=r.sharedMaterials;
                if(mats.Length==0)r.sharedMaterial=MatFor(r.name);
                else
                {
                    for(int i=0;i<mats.Length;i++)mats[i]=MatFor(r.name);
                    r.sharedMaterials=mats;
                }
                r.shadowCastingMode=noShadow?ShadowCastingMode.Off:ShadowCastingMode.On;
                r.receiveShadows=!noShadow;
                r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                if(lod==0){near.Add(r);nearTris+=m.triangles.Length/3;}
                else {far.Add(r);farTris+=m.triangles.Length/3;}
            }
            if(file=="Ch1RefArch" || file=="Ch1RefKeeperIsland")
                SplitCanopyLod(go.transform,near,far,file=="Ch1RefArch"?.56f:.55f);
            if(far.Count>0)
            {
                var group=go.AddComponent<LODGroup>();
                group.fadeMode=LODFadeMode.None;
                group.SetLODs(new[]{new LOD(.155f,near.ToArray()),new LOD(.009f,far.ToArray())});
                group.RecalculateBounds();
            }
            log.AppendLine($"{name}: {nearTris} / {farTris} near/far tris, {near.Count}/{far.Count} pieces.");
            return go;
        }

        internal static void SplitCanopyLod(Transform parent,List<Renderer> near,List<Renderer> far,float transition)
        {
            static bool Tree(Renderer r)=>Contains(r.name,"Conifers")||Contains(r.name,"Bark")||Contains(r.name,"Keeper_Scrub");
            var high=near.FindAll(Tree);
            var low=far.FindAll(Tree);
            if(high.Count==0 || low.Count==0)throw new InvalidOperationException("Both wind-pruned canopy tiers are required.");
            var collection=new GameObject("Coastal canopy LOD").transform;
            collection.SetParent(parent,false);
            foreach(Renderer r in high)r.transform.SetParent(collection,true);
            foreach(Renderer r in low)r.transform.SetParent(collection,true);
            near.RemoveAll(r=>Tree(r));
            far.RemoveAll(r=>Tree(r));
            // Near leaves need their full silhouettes in the eye pass, but the soft canopy
            // shadow can use the same low model without submitting the detailed branch mesh again.
            foreach(Renderer tree in high)tree.shadowCastingMode=ShadowCastingMode.Off;
            foreach(Renderer tree in low)
            {
                if(Contains(tree.name,"Bark"))continue;
                var proxy=new GameObject("Low canopy shadow only");
                proxy.layer=tree.gameObject.layer;
                proxy.transform.SetParent(tree.transform,false);
                proxy.AddComponent<MeshFilter>().sharedMesh=tree.GetComponent<MeshFilter>().sharedMesh;
                var shade=proxy.AddComponent<MeshRenderer>();
                shade.sharedMaterials=tree.sharedMaterials;
                shade.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
                shade.receiveShadows=false;
                high.Add(shade);
            }
            var lod=collection.gameObject.AddComponent<LODGroup>();
            lod.fadeMode=LODFadeMode.None;
            lod.SetLODs(new[]{new LOD(transition,high.ToArray()),new LOD(.012f,low.ToArray())});
            lod.RecalculateBounds();
        }

        private static Material MatFor(string name)
        {
            if(Contains(name,"WarmFixtures") || Contains(name,"HamletGlass"))return Material("Glow",4,.12f,0,.70f);
            if(Contains(name,"UnlitGlass") || Contains(name,"Glazing"))return Material("LanternGlassDark",4,.18f,0,0);
            if(Contains(name,"Limestone"))return Material("IvoryAshlar",-1,.33f,0,0,new Color(1.30f,1.22f,1.08f));
            if(Contains(name,"Horizon"))return Material("Horizon",2,.02f,0,0);
            if(Contains(name,"CoastalTurf"))return Material("TurfSward",2,.18f,0,0);
            if(Contains(name,"TurfFringe"))return Material("TurfFringe",2,.10f,0,0);
            if(Contains(name,"CoastalGrass"))return Material("GrassBlades",2,.13f,0,0);
            if(Contains(name,"RockMoss"))return Material("MossCushions",2,.22f,0,0);
            if(Contains(name,"Bark"))return Material("Bark",1,.51f,0,0);
            if(Contains(name,"Conifer")||Contains(name,"Vegetation")||Contains(name,"Botanical")||Contains(name,"Shrub")||Contains(name,"Scrub"))
                return Material("Leaves",2,.23f,0,0);
            if(name==Sea1RockBuilder.BuoyName||Contains(name,"Iron")||Contains(name,"Roof")||Contains(name,"Cap")||Contains(name,"Metal"))
                return Material("MarineIron",3,.43f,0,0);
            if(Contains(name,"Hamlet") && Contains(name,"Timber"))return MarineWoodFinishBuilder.Hamlet();
            if(Contains(name,"CottageAndRails"))return MarineWoodFinishBuilder.Cottage();
            if(Contains(name,"Wood")||Contains(name,"Timber")||Contains(name,"Skiff")||Contains(name,"Gunwale")||
                Contains(name,"Hemp")||Contains(name,"Cloth")||Contains(name,"Sail"))
                return Material("WoodCloth",1,.46f,0,0);
            return Material("BedRock",0,.46f,.91f,0);
        }

        private static bool Contains(string name,string test)=>name.IndexOf(test,StringComparison.OrdinalIgnoreCase)>=0;

        private static Material Material(string id,float kind,float grain,float damp,float glow,Color? tint=null)
        {
            string name="M_RefCoast"+id;
            string path=MaterialRoot+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null)
            {
                var shader=Shader.Find("MyVrGame/ReferenceCoast");
                if(shader==null)throw new InvalidOperationException("Reference Coast surface shader did not import.");
                m=new Material(shader){name=name};AssetDatabase.CreateAsset(m,path);
            }
            m.SetColor("_BaseColor",tint??Color.white);
            m.SetTexture("_BaseMap",ChapterAssetsBuilder.Load<Texture2D>(id == "IvoryAshlar"
                ? Quest3ArtBuilder.ModelsRoot + "/LightHouse/Textures/LH_StoneCream_Albedo.png"
                : "Assets/_Game/Art/Textures/Sea1Slate/SlateGrain1024.jpg"));
            m.SetFloat("_Surface",kind);m.SetFloat("_Weather",grain);
            m.SetFloat("_Wet",damp);m.SetFloat("_Lamp",glow);
            SetLocal(m,"_COAST_BEDROCK",id=="BedRock");
            SetLocal(m,"_COAST_FOLIAGE",id=="Leaves");
            SetLocal(m,"_COAST_GRASS",id=="GrassBlades");
            SetLocal(m,"_COAST_MOSS",id=="MossCushions");
            SetLocal(m,"_COAST_BARK",id=="Bark");
            SetLocal(m,"_COAST_TURF",id=="TurfSward");
            SetLocal(m,"_COAST_FRINGE",id=="TurfFringe");
            if(id=="BedRock")m.SetTexture("_BeddingMap",MappedData("CoastalBeddingData",1024));
            if(id=="TurfSward"||id=="TurfFringe")m.SetTexture("_SwardMap",MappedData("CoastalSwardData",512));
            if(id=="Leaves")m.SetTexture("_BaseMap",MappedData("CoastalSwardData",512));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void SetLocal(Material m,string name,bool enabled)
        {
            if(enabled)m.EnableKeyword(name);
            else m.DisableKeyword(name);
        }

        private static Texture2D MappedData(string name,int size)
        {
            string path=SceneBuilder.CodeRoot+"/Art/Textures/Sea1Slate/"+name+".png";
            if(!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing original art detail texture "+name);
            var settings=importer.GetPlatformTextureSettings("Android");
            if(importer.sRGBTexture || !importer.mipmapEnabled || importer.wrapMode!=TextureWrapMode.Repeat ||
                importer.filterMode!=FilterMode.Trilinear || !settings.overridden ||
                settings.format!=TextureImporterFormat.ASTC_6x6 || settings.maxTextureSize!=size)
            {
                importer.sRGBTexture=false;importer.mipmapEnabled=true;
                importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;
                settings.overridden=true;settings.format=TextureImporterFormat.ASTC_6x6;settings.maxTextureSize=size;
                importer.SetPlatformTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Use the existing surfaces, independent of which visual LOD is visible. Leave walking and hand masks alone.
        public static void InstallBoatCollision(Transform world)
        {
            int exclude = ~LayerMask.GetMask("Boat", "Oar");
            foreach (var f in world.GetComponentsInChildren<MeshFilter>())
            {
                if (f.name is not ("KeeperHomeIsland_LOD1" or "KeeperQuaySteps_LOD1" or "Sea1SandPocket" or
                    "IslandApron_LOD0" or "Ch1RefArch_ArchScree_LOD0" or "HamletTimber_LOD1" or "HamletSkiffs_LOD1" or
                    "JettyStructural_LOD0" or "HomeJettyStructural_LOD0" or "JettyDressing_Float_LOD0" or
                    "HomeDressing_Float_LOD0" or "Keeper catwalk joining the existing jetty")) continue;
                if (!f.TryGetComponent(out MeshCollider surface)) surface = f.gameObject.AddComponent<MeshCollider>();
                surface.sharedMesh = f.sharedMesh;
                surface.excludeLayers = exclude;
            }
            foreach (var prop in world.GetComponentsInChildren<ReferenceCoastFloat>())
            {
                bool buoy = prop.name == Sea1RockBuilder.BuoyName;
                if (!prop.TryGetComponent(out CapsuleCollider hull)) hull = prop.gameObject.AddComponent<CapsuleCollider>();
                hull.direction = buoy ? 1 : 2;
                hull.center = buoy ? Vector3.up * .35f : new Vector3(0f, .25f, -.16f);
                hull.radius = buoy ? .64f : .94f;
                hull.height = buoy ? 1.5f : 6.16f;
                hull.excludeLayers = exclude;
                if (!prop.TryGetComponent(out Rigidbody body)) body = prop.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        private static void AddShoreCollision(Transform host)
        {
            foreach(var f in host.GetComponentsInChildren<MeshFilter>())
            {
                if(f.sharedMesh==null || !f.name.EndsWith("_LOD1",StringComparison.OrdinalIgnoreCase) ||
                   !(Contains(f.name,"Headland")||Contains(f.name,"TidalArch")||Contains(f.name,"Cliff")||Contains(f.name,"LayeredRock")||Contains(f.name,"Bedrock")))continue;
                f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
        }

        private static void DressPier(Transform parent,Transform jetty,Transform island)
        {
            if(jetty==null)return;
            // The strip from the original jetty must round the rocky toe, not end inside it.
            // The last approach follows the axis and defined Unity coordinates of the true first step.
            Vector3 start=jetty.TransformPoint(.80f,.485f,7.35f);
            Vector3 outboard=island.TransformPoint(new Vector3(-13.55f,.321f,-12.65f));
            Vector3 landing=island.TransformPoint(new Vector3(-2.20f,.407f,-12.48f));
            Vector3 step=island.TransformPoint(new Vector3(-2.20f,.538f,-10.01f));
            var link=Replace(parent,"Keeper catwalk joining the existing jetty");
            link.position=start;
            var wood=MarineWoodFinishBuilder.Catwalk();
            var temporary=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube=temporary.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temporary);
            var parts=new List<CombineInstance>(226);
            Vector3[] cubePositions=cube.vertices;
            Vector3[] cubeNormals=cube.normals;
            var plankUv=new List<Vector2>(cubePositions.Length*226);
            var plankShade=new List<Color>(cubePositions.Length*226);
            AddDeck(start,outboard);
            AddDeck(outboard,landing);
            AddDeck(landing,step);
            AddRest(outboard,landing-outboard);
            AddRest(landing,step-landing);
            var end=new GameObject("Scenic stair sill").transform;
            end.SetParent(link,false);end.position=step;
            string path=ArtRoot+"/MS_KeeperCatwalk.asset";
            var model=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(model==null){model=new Mesh{name="Keeper catwalk"};AssetDatabase.CreateAsset(model,path);}
            model.Clear();
            model.CombineMeshes(parts.ToArray(),true,true);
            if(model.vertexCount!=plankUv.Count)
                throw new InvalidOperationException("Stepped boardwalk grain no longer matches its connected boards.");
            model.SetUVs(0,plankUv);
            model.SetColors(plankShade);
            EditorUtility.SetDirty(model);
            link.gameObject.AddComponent<MeshFilter>().sharedMesh=model;
            link.gameObject.AddComponent<MeshRenderer>().sharedMaterial=wood;

            void AddDeck(Vector3 a,Vector3 b)
            {
                // Close the gaps between piles under the boards. A blade hooked behind a pile can pin both oars.
                var rail = new GameObject("CatwalkWaterline").transform;
                rail.SetParent(link, false);
                rail.SetPositionAndRotation((a + b) * .5f - Vector3.up * .7f, Quaternion.LookRotation(b - a));
                var side = rail.gameObject.AddComponent<BoxCollider>();
                side.size = new Vector3(1.38f, 1.4f, (b - a).magnitude);
                side.excludeLayers = ~LayerMask.GetMask("Boat", "Oar");

                Vector3 level=b-a;level.y=0f;
                Quaternion bearing=Quaternion.LookRotation(level.normalized);
                int boards=Mathf.Max(2,Mathf.CeilToInt(level.magnitude/.31f));
                float width=level.magnitude/boards;
                for(int i=0;i<boards;i++)
                {
                    Vector3 at=Vector3.Lerp(a,b,(i+.5f)/boards);
                    AddTimber(at,bearing,new Vector3(1.38f,.113f,width-.008f));
                    if(i%8==0)AddPiles(at,bearing);
                }
            }
            void AddRest(Vector3 p,Vector3 forward)
            {
                forward.y=0f;
                Quaternion bearing=Quaternion.LookRotation(forward);
                for(int i=-2;i<=2;i++)
                    AddTimber(p+bearing*Vector3.forward*(i*.338f)+Vector3.up*.003f,
                        bearing,new Vector3(1.59f,.109f,.333f));
                AddPiles(p,bearing);
            }
            void AddPiles(Vector3 at,Quaternion bearing)
            {
                float height=at.y+.85f;
                foreach(int side in new[]{-1,1})
                {
                    Vector3 pile=at+bearing*Vector3.right*(side*.56f)-Vector3.up*(height*.5f+.04f);
                    AddTimber(pile,bearing,new Vector3(.171f,height,.18f));
                }
            }
            void AddTimber(Vector3 point,Quaternion bearing,Vector3 size)
            {
                int index=parts.Count;
                parts.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(point-start,bearing,size)});
                int major=Largest(size);
                float offsetU=Mathf.Repeat(Mathf.Sin(2.91f+index*24.13f)*959.33f,1f);
                float offsetV=Mathf.Repeat(Mathf.Sin(.13f+index*61.03f)*437.56f,1f);
                for(int i=0;i<cubePositions.Length;i++)
                {
                    int face=Largest(new Vector3(Mathf.Abs(cubeNormals[i].x),Mathf.Abs(cubeNormals[i].y),Mathf.Abs(cubeNormals[i].z)));
                    int grain=major==face?(major+1)%3:major;
                    int across=3-grain-face;
                    Vector3 metric=Vector3.Scale(cubePositions[i],size);
                    plankUv.Add(new Vector2(metric[across]*2.5f+offsetU,metric[grain]*.5f+offsetV));
                    float dye=(.88f+.24f*offsetU)*(face==major?.77f:1f);
                    plankShade.Add(new Color(.33f*dye,.296f*dye,.242f*dye,1f));
                }
            }
            int Largest(Vector3 v)=>v.x>=v.y&&v.x>=v.z?0:v.y>=v.z?1:2;
        }

        internal static Transform Replace(Transform parent,string name)
        {
            var old=parent.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }

        private static GameObject FindRoot(Scene scene,string name)
        {
            foreach(var root in scene.GetRootGameObjects())if(root.name==name)return root;
            throw new InvalidOperationException(scene.name+": no "+name);
        }
    }
}
