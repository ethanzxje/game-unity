using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MyVrGame.Environment;
using MyVrGame.Puzzle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Scene-local finishes and fixture joinery. Does not alter the v4 puzzle poses, colliders or materials in the import prefab.</summary>
    public static class LampRoomFinishBuilder
    {
        public const string FinishPath=LampRoomBuilder.MaterialsDir+"/GalleryFinish";

        public static string Refresh(bool rebakeRoom=false)
        {
            BuilderUtil.RefuseDirtyScenes();
            bool allowAsync = ShaderUtil.allowAsyncCompilation;
            try
            {
                if (rebakeRoom) ShaderUtil.allowAsyncCompilation = false;
                Scene scene = SceneManager.GetSceneByPath(LampRoomBuilder.ScenePath);
                // The Persistent rig's fader can cover the downward face during an additive bake.
                if (!scene.isLoaded || (rebakeRoom && SceneManager.sceneCount > 1))
                    scene = EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath, OpenSceneMode.Single);
                var present = Array.Find(scene.GetRootGameObjects(), root => root.name == "Present");
                if (present == null) throw new InvalidOperationException("LampRoom Present root not found.");
                var log = new StringBuilder();
                Install(scene, present.transform, log, rebakeRoom);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("LampRoom finish could not save.");
                AssetDatabase.SaveAssets();
                return log.ToString();
            }
            finally { ShaderUtil.allowAsyncCompilation = allowAsync; }
        }

        public static void Install(Scene scene,Transform present,StringBuilder log,bool rebakeRoom=false)
        {
            BuilderUtil.EnsureFolder(FinishPath);
            Transform fixtures=present.Find("GalleryFinish");
            if(fixtures!=null) UnityEngine.Object.DestroyImmediate(fixtures.gameObject);
            var additions=new GameObject("GalleryFinish").transform;
            additions.SetParent(present,false);

            ReferenceCoastBuilder.ApplyGallery(scene,present,log,rebakeRoom);
            Material glass=Quest3ArtBuilder.LensGlass();
            Material iron=Mat("M_GalleryForgedIron","Universal Render Pipeline/Lit");
            iron.SetColor("_BaseColor",new Color(.205f,.207f,.183f));
            iron.SetFloat("_Smoothness",.31f);
            iron.SetFloat("_Metallic",.32f);
            var cache=new Dictionary<string,Material>();
            int optics=0, finishCount=0;
            foreach(Renderer r in present.GetComponentsInChildren<Renderer>(true))
            {
                // A 1024 px cascade across the 25 m view cannot resolve the small tabletop hardware reliably.
                if (r is MeshRenderer && r.shadowCastingMode!=ShadowCastingMode.Off &&
                    (r.name=="Door_Glass" || r.name=="Window_Glass" || r.bounds.size.sqrMagnitude<.24f*.24f))
                {
                    r.shadowCastingMode=ShadowCastingMode.Off;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                var mats=r.sharedMaterials;
                bool changed=false;
                for(int i=0;i<mats.Length;i++)
                {
                    Material original=mats[i];
                    if(original==null) continue;
                    string name=original.name.Replace("M_Gallery_","");
                    Material next=null;
                    if (name=="LR_LensGlass" || name=="M_GalleryPrisms" || name=="M_GalleryMoonPrisms" || name=="M_GallerySunsetPrisms" || name=="M_GalleryDawnPrisms")
                    {
                        next=glass;optics++;
                    }
                    else if (name=="LR_Brass" || name.StartsWith("MR_Brass",StringComparison.Ordinal) ||
                             name=="LR_FloorPlate" || name=="LR_IronPaint" || name=="LR_Wood" ||
                             name=="LR_TableWood" || name=="MR_MirrorFront" || name=="MR_MirrorBack")
                    {
                        if(!cache.TryGetValue(name,out next))
                        {
                            next=Finish(original,name);
                            cache.Add(name,next);
                        }
                        finishCount++;
                    }
                    if(next!=null && next!=original){mats[i]=next;changed=true;}
                }
                if(changed)
                {
                    r.sharedMaterials=mats;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            }

            FitShelf(additions,iron);
            FitFootContacts(present,additions);
            FitWick(scene,present,iron);
            FitGallerySea(present);
            FitBeacon(present);
            FitSoftRays(present);
            WireNightfall(present);
            FitRoomProbe(scene,present,additions,log,rebakeRoom);
            log.AppendLine($"LampRoom gallery: {optics} mesh prism slots, {finishCount} surface slots, timber shelf joinery/contact, warm wick and window water. No pose, input or collider changes.");
        }

        private static Material Finish(Material original,string name)
        {
            string full=FinishPath+"/M_Gallery_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(full);
            if(m==null)
            {
                m=new Material(original){name="M_Gallery_"+name};
                AssetDatabase.CreateAsset(m,full);
            }
            float rough=.44f, normal=.62f;
            Color tint=Color.white;
            if(name.Contains("Brass"))
            {
                rough=.46f;normal=.65f;tint=new Color(.78f,.67f,.52f);
            }
            else if(name=="LR_FloorPlate" || name=="LR_IronPaint")
            {
                rough=.29f; normal=.48f;tint=name=="LR_FloorPlate"?new Color(.82f,.86f,.83f):new Color(.74f,.82f,.82f);
            }
            else if(name.Contains("Wood"))
            {
                rough=.30f;normal=.52f; tint=new Color(.88f,.81f,.71f);
            }
            else if(name=="MR_MirrorFront")
            {
                // A softly aged reflective face; no realtime planar-reflection camera.
                rough=.76f;normal=.22f;tint=new Color(.76f,.78f,.73f);
                m.SetFloat("_Metallic",.88f);
            }
            m.SetColor("_BaseColor",tint);
            m.SetFloat("_Smoothness",rough);
            m.SetFloat("_BumpScale",normal);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void FitShelf(Transform dest,Material iron)
        {
            Vector3 shelf=LampRoomLayout.Point(LampRoomLayout.ShelfPolar);
            var mount=new GameObject("Forged shelf brackets").transform;
            mount.SetParent(dest,false);
            mount.SetPositionAndRotation(shelf,Quaternion.LookRotation(new Vector3(-shelf.x,0,-shelf.z)));
            var forging=BuildBevelMesh();
            var dull=Mat("M_GalleryFasteners","Universal Render Pipeline/Lit");
            dull.SetColor("_BaseColor",new Color(.32f,.26f,.16f));
            dull.SetFloat("_Metallic",.51f);
            dull.SetFloat("_Smoothness",.40f);
            foreach(float offset in new[]{-.395f,.395f})
            {
                LocalMesh(mount,"Wall shoe",forging,iron,new Vector3(offset,-.168f,-.130f),
                    Quaternion.identity,new Vector3(.062f,.265f,.031f));
                LocalMesh(mount,"Under-shelf rail",forging,iron,new Vector3(offset,-.047f,.006f),
                    Quaternion.identity,new Vector3(.060f,.027f,.272f));
                Vector3 from=new Vector3(offset,-.261f,-.107f),to=new Vector3(offset,-.060f,.118f);
                LocalMesh(mount,"Diagonal brace",forging,iron,(from+to)*.5f,Quaternion.LookRotation(to-from),
                    new Vector3(.043f,.027f,(to-from).magnitude));
                foreach(float height in new[]{-.087f,-.225f})
                    LocalMesh(mount,"Weathered rivet",forging,dull,new Vector3(offset,height,-.107f),
                        Quaternion.Euler(0f,0f,45f),new Vector3(.022f,.022f,.014f));
            }
        }

        private static void FitFootContacts(Transform present,Transform additions)
        {
            var tris=new List<int>();var verts=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();
            void Mark(Vector3 p,float width,float depth,float weight)
            {
                p.y=.013f;
                int n=verts.Count;
                for(int v=0;v<4;v++)
                {
                    float x=(v&1)==0?-1:1;float y=(v&2)==0?-1:1;
                    verts.Add(p+new Vector3(width*x,0,depth*y));uv.Add(new Vector2(x,y));
                    colors.Add(new Color(weight,0,0,1));
                }
                tris.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});
            }
            foreach(string name in new[]{"RepairTable","LensTable"})
            {
                Transform table=present.Find(name);
                if(table==null)continue;
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                    Mark(table.position+table.right*(x*.236f)+table.forward*(z*.187f),.098f,.104f,.52f);
            }
            Mark(LampRoomLayout.MirrorStand,.24f,.24f,.33f);
            Mark(LampRoomLayout.Keepsake,.26f,.26f,.32f);
            var geom=MeshAsset("FootContactMesh");
            geom.Clear();
            geom.SetVertices(verts);geom.SetUVs(0,uv);geom.SetColors(colors);geom.SetTriangles(tris,0);
            geom.RecalculateBounds();
            EditorUtility.SetDirty(geom);
            LocalMesh(additions,"Soft contact under fixtures",geom,Mat("M_GalleryContact","MyVrGame/GalleryContact"),
                Vector3.zero,Quaternion.identity,Vector3.one);
        }

        private static void FitWick(Scene scene,Transform present,Material iron)
        {
            Transform wick=LampRoomBuilder.FindDeep(present,"Wick");
            if(wick==null)throw new InvalidOperationException("Wick root missing.");
            Transform flame=wick.Find("Flame");
            Light point=wick.Find("LampLight").GetComponent<Light>();
            var unit=BuildBevelMesh();
            Transform old=wick.Find("WickHolderGeometry");
            if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            LocalMesh(wick,"WickHolderGeometry",unit,iron,new Vector3(0,.012f,0),
                Quaternion.Euler(0,45f,0),new Vector3(.055f,.018f,.055f));
            flame.localPosition=new Vector3(0f,.028f,0f);
            flame.localScale=Vector3.one;
            flame.localRotation=Quaternion.identity;
            flame.GetComponent<MeshFilter>().sharedMesh=FlameMesh();
            var mesh=flame.GetComponent<MeshRenderer>();
            mesh.sharedMaterial=Mat("M_GalleryWick","MyVrGame/GalleryWick");
            mesh.shadowCastingMode=ShadowCastingMode.Off;
            mesh.receiveShadows=false;
            var glow=flame.GetComponent<GalleryFlame>();
            if(glow==null)glow=flame.gameObject.AddComponent<GalleryFlame>();
            BuilderUtil.SetRef(glow,"wickLamp",point);
            point.transform.localPosition=new Vector3(0,.075f,0);
            point.color=new Color32(255,172,98,255);
            point.range=3.25f;
            point.enabled=false;
            flame.gameObject.SetActive(false);

            var lighting=Sea1Builder.InScene<LampRoomLighting>(scene);
            var so=new SerializedObject(lighting);
            so.FindProperty("localFlameOwnsLamp").boolValue=true;
            so.FindProperty("coldFill").colorValue=new Color32(151,175,219,255);
            so.FindProperty("warmFill").colorValue=new Color32(194,163,138,255);
            so.FindProperty("coldIntensity").floatValue=.34f;
            so.FindProperty("warmIntensity").floatValue=.49f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void WireNightfall(Transform present)
        {
            var lighting=Sea1Builder.InScene<LampRoomLighting>(present.gameObject.scene);
            BuilderUtil.SetRef(lighting,"sky",present.Find("Sun").GetComponent<EnvironmentApplier>());
            BuilderUtil.SetRef(lighting,"moonlit",TimeOfDayBuilder.Load(CoastalNightBuilder.GalleryPreset));
            BuilderUtil.SetRef(lighting,"sunShaft",present.Find("SunShaft").GetComponent<Renderer>());
            BuilderUtil.SetRef(lighting,"sunPatch",present.Find("SunPatchLight").GetComponent<Light>());
        }

        private static void FitGallerySea(Transform present)
        {
            var plane=present.Find("Sea");
            plane.localScale=new Vector3(128f,1f,128f);
            Material water=Mat("M_GalleryDawnSea","MyVrGame/GallerySea");
            var crossing=ChapterAssetsBuilder.Load<Material>(Sea1ShelvesBuilder.ReferenceMaterialPath);
            water.SetTexture("_Bathymetry",crossing.GetTexture("_Bathymetry"));
            water.SetVector("_BathymetryRect",crossing.GetVector("_BathymetryRect"));
            water.SetTexture("_RippleA",crossing.GetTexture("_RippleA"));
            water.SetVector("_RippleAParams",crossing.GetVector("_RippleAParams"));
            water.SetTexture("_ShowcaseSky",crossing.GetTexture("_ShowcaseSky"));
            Color offshore=new Color32(29,60,75,255);
            water.SetColor("_BaseColor",offshore);
            EditorUtility.SetDirty(water);
            plane.GetComponent<MeshRenderer>().sharedMaterial=water;
            var lighting=Sea1Builder.InScene<LampRoomLighting>(present.gameObject.scene);
            var serialized=new SerializedObject(lighting);
            // LampRoomLighting writes this material at runtime. Keep the distant water a body of blue;
            // the new wick adds warmth locally instead of recolouring the whole sea like an orange flat card.
            serialized.FindProperty("coldSea").colorValue=offshore;
            serialized.FindProperty("warmSea").colorValue=new Color32(34,64,79,255);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void FitBeacon(Transform present)
        {
            var beam=present.Find("LensYaw/Beam");
            var spot=beam.Find("BeamLight").GetComponent<Light>();
            spot.innerSpotAngle=spot.spotAngle*.35f;
            const string shader="MyVrGame/GalleryBeam";
            var material=Mat("M_GalleryBeam",shader);
            material.shader=Shader.Find(shader);
            material.SetTexture("_BaseMap",ChapterAssetsBuilder.Load<Texture2D>(LampRoomBuilder.MaterialsDir+"/BeamFade.asset"));
            material.SetColor("_BaseColor",new Color(1f,.86f,.57f,.08f));
            beam.Find("BeamCone").GetComponent<Renderer>().sharedMaterial=material;
        }

        /// <summary>Fit and tint the mirror task's rays to the dawn sun (also run by LampRoomBuilder.RefreshMirrorLight).</summary>
        public static void FitSoftRays(Transform present)
        {
            // Use the same incident ray as the puzzle and the sun disk. Only scene-side light dressing:
            // the mirror, latch radius, dwell and slots are still owned by LampPuzzleController.
            Vector3 mirror = present.Find("Mirror").position;
            var sun = present.Find("Sun").GetComponent<Light>();
            sun.shadows = LightShadows.Hard;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .22f;
            Vector3 toSun = -sun.transform.forward;
            var shaft = present.Find("SunShaft");
            var horizontal = new Vector2(toSun.x,toSun.z);
            var offset = mirror - present.position;
            var r = new Vector2(offset.x,offset.z);
            float b = Vector2.Dot(r,horizontal);
            float a = horizontal.sqrMagnitude;
            float wall = LampRoomLayout.WallRadius;
            float end = (-b + Mathf.Sqrt(b*b + a*(wall*wall-r.sqrMagnitude)))/a;
            const float near = .055f;
            shaft.SetPositionAndRotation(mirror + toSun*((end+near)*.5f),Quaternion.FromToRotation(Vector3.up,toSun));
            shaft.localScale = new Vector3(.31f,(end-near)*.5f,.31f);
            if(present.Find("SunPatchLight")?.GetComponent<Light>() is Light spot)
            {
                spot.transform.SetPositionAndRotation(mirror + toSun*(end-.045f),Quaternion.LookRotation(-toSun));
                spot.color=sun.color;
                spot.spotAngle=21f;
                spot.intensity=1.12f;
            }
            // Playtest 2026-12-18 ("the light is very hard to see"): shaft .13 -> .25, bounce .23 -> .50 and fading along
            // its length; the spot is a soft additive disc whose colour LampPuzzleController drives (cold to hot).
            BuilderUtil.EnsureFolder(FinishPath);
            TintRay(shaft,"M_GalleryDawnShaft",new Color(1f,.81f,.54f,LampRoomBuilder.SunShaftAlpha));
            TintRay(present.Find("ReflectedBeam/Core"),"M_GalleryDawnBounce",new Color(1f,.83f,.54f,LampRoomBuilder.ReflectedBeamAlpha));
            TintRay(present.Find("LightSpot"),"M_GalleryDawnSpot",new Color(1f,.88f,.65f,.75f));
        }

        private static void TintRay(Transform t,string name,Color color)
        {
            var r=t?.GetComponent<Renderer>();
            if(r==null)return;
            string path=FinishPath+"/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(r.sharedMaterial){name=name};
                AssetDatabase.CreateAsset(material,path);
            }
            if(material!=r.sharedMaterial && material.shader!=r.sharedMaterial.shader)
            {
                // The source look moved to another shader (the soft spot): the finish copy follows it.
                material.shader=r.sharedMaterial.shader;
                material.CopyPropertiesFromMaterial(r.sharedMaterial);
            }
            if(material!=r.sharedMaterial && material.HasProperty("_LengthFade"))
                material.SetFloat("_LengthFade",r.sharedMaterial.GetFloat("_LengthFade"));
            material.SetColor("_BaseColor",color);
            EditorUtility.SetDirty(material);
            r.sharedMaterial=material;
        }

        private static void FitRoomProbe(Scene scene,Transform present,Transform additions,StringBuilder log,bool rebake)
        {
            const string path=FinishPath+"/T_GalleryWorkshopGiltDawn.png";
            var anchor=new GameObject("Static gallery reflection").transform;
            anchor.SetParent(additions,false);
            anchor.localPosition=new Vector3(-.18f,1.50f,.55f);
            var probe=anchor.gameObject.AddComponent<ReflectionProbe>();
            probe.mode=ReflectionProbeMode.Custom;
            probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            probe.clearFlags=ReflectionProbeClearFlags.Skybox;
            probe.cullingMask=~0;
            probe.nearClipPlane=.09f;
            probe.farClipPlane=ReferenceCoastBuilder.Values(true).FogEnd;
            probe.resolution=128;
            probe.hdr=false;
            probe.boxProjection=true;
            probe.size=new Vector3(4.31f,3.55f,4.31f);
            probe.center=new Vector3(.18f,.24f,-.55f);
            probe.blendDistance=.27f;
            probe.importance=1;
            var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if(cube==null || rebake)
            {
                var keep=new List<Renderer>();
                Scene previous=SceneManager.GetActiveScene();
                try
                {
                    SceneManager.SetActiveScene(scene);
                    present.Find("Sun").GetComponent<EnvironmentApplier>().ApplyNow();
                    // Built-in Custom probe baking otherwise excludes non-static workshop meshes.
                    // Runtime remains Custom with a saved texture and no render scheduling.
                    probe.renderDynamicObjects=true;
                    foreach(Renderer r in present.GetComponentsInChildren<Renderer>(true))
                    {
                        if(!r.enabled)continue;
                        if(r.name=="Mirror_Front" || r.name=="Lens_Glass" || r.name=="BeamCone" ||
                           r.name=="Flame" || r.name=="SunShaft" || r.name=="LightSpot" ||
                           r.name=="Core" || r.name=="Panel" || r.GetComponentInParent<Canvas>()!=null ||
                           InEndCard(r.transform,present))
                        {keep.Add(r);r.enabled=false;}
                    }
                    // Unity bakes directly to an importable asset. Keep the previous strip if a cold bake fails.
                    var previousStrip = File.Exists(path) ? File.ReadAllBytes(path) : null;
                    var strip = new Texture2D(2, 2);
                    try
                    {
                        if (!Lightmapping.BakeReflectionProbe(probe, path) || !strip.LoadImage(File.ReadAllBytes(path)))
                            throw new InvalidOperationException("Unable to bake the static gallery reflection.");
                        string fault = BuilderUtil.CubeFault(strip);
                        if (fault != null) throw new InvalidOperationException(fault + " Retry with LampRoom already open.");
                    }
                    catch
                    {
                        if (previousStrip != null)
                        {
                            File.WriteAllBytes(path, previousStrip);
                            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                        }
                        else AssetDatabase.DeleteAsset(path);
                        throw;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(strip); }
                    cube=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                }
                finally
                {
                    probe.renderDynamicObjects=false;
                    foreach(Renderer r in keep)r.enabled=true;
                    if(previous.IsValid() && previous.isLoaded)SceneManager.SetActiveScene(previous);
                }
            }
            if(cube==null)throw new InvalidOperationException("Gallery probe must import a cubemap.");
            probe.customBakedTexture=cube;
            log.AppendLine("Gallery: one 128px room reflection baked offline; no runtime reflection camera.");
        }

        private static bool InEndCard(Transform t,Transform present)
        {
            for (;t!=null && t!=present;t=t.parent)
                if(t.name=="TitleCard" || t.name=="CreditsTeam" || t.name=="CreditsSound")return true;
            return false;
        }

        private static Mesh FlameMesh()
        {
            Mesh result=MeshAsset("WickFlameMesh");
            if(result.vertexCount!=0)return result;
            float[] h={0,.012f,.033f,.063f,.091f,.111f,.122f};
            float[] r={.003f,.009f,.014f,.011f,.0069f,.0029f,.00045f};
            const int sides=18;
            var v=new Vector3[h.Length*sides];var uv=new Vector2[v.Length];
            var tri=new List<int>((h.Length-1)*sides*6);
            for(int j=0;j<h.Length;j++) for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides;
                float y=h[j]/h[h.Length-1];
                int index=j*sides+i;
                v[index]=new Vector3(Mathf.Cos(a)*r[j]*(.89f+.16f*Mathf.Sin(y*2.5f))+.008f*y*y,h[j],Mathf.Sin(a)*r[j]*.77f);
                uv[index]=new Vector2((float)i/sides,y);
                if(j==h.Length-1)continue;
                int n=j*sides+(i+1)%sides;
                tri.AddRange(new[]{index,index+sides,n,n,index+sides,n+sides});
            }
            result.vertices=v;result.uv=uv;result.SetTriangles(tri,0);
            result.RecalculateNormals();result.RecalculateBounds();
            EditorUtility.SetDirty(result);
            return result;
        }

        private static Mesh BuildBevelMesh()
        {
            Mesh m=MeshAsset("ForgedSupportStock");
            if(m.vertexCount!=0)return m;
            // Eight-sided brushed stock, closed on both ends. The bevel is continuous through the loaded brace.
            var v=new Vector3[16];var tri=new List<int>();
            Vector2[] ring={new Vector2(-.36f,-.50f),new Vector2(.36f,-.50f),new Vector2(.50f,-.36f),
                new Vector2(.50f,.36f),new Vector2(.36f,.50f),new Vector2(-.36f,.50f),
                new Vector2(-.50f,.36f),new Vector2(-.50f,-.36f)};
            for(int i=0;i<8;i++)
            {
                v[i]=new Vector3(ring[i].x,ring[i].y,-.5f);
                v[i+8]=new Vector3(ring[i].x,ring[i].y,.5f);
                int n=(i+1)%8;
                tri.AddRange(new[]{i,n,i+8,n,n+8,i+8});
                if(i>0 && i<7)tri.AddRange(new[]{0,i+1,i,8,i+8,i+9});
            }
            m.vertices=v;m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();EditorUtility.SetDirty(m);
            return m;
        }

        private static Mesh MeshAsset(string name)
        {
            string path=FinishPath+"/"+name+".asset";
            Mesh m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(m==null){m=new Mesh{name=name};AssetDatabase.CreateAsset(m,path);}
            return m;
        }

        private static Material Mat(string name,string shaderName)
        {
            string path=FinishPath+"/"+name+".mat";
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null)
            {
                Shader shader=Shader.Find(shaderName);
                if(shader==null)throw new InvalidOperationException($"Missing {shaderName}");
                m=new Material(shader){name=name};AssetDatabase.CreateAsset(m,path);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void LocalMesh(Transform parent,string name,Mesh mesh,Material m,Vector3 p,Quaternion q,Vector3 scale)
        {
            var g=new GameObject(name);
            g.transform.SetParent(parent,false);
            g.transform.SetLocalPositionAndRotation(p,q);
            g.transform.localScale=scale;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=m;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
