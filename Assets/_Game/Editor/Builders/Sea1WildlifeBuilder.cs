using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Core;
using MyVrGame.Environment;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    public static class Sea1WildlifeBuilder
    {
        public const string GullPath = SceneBuilder.CodeRoot + "/Art/Models/Sea1Props/Sea1Gull.fbx";
        public const string SpeciesModelRoot=SceneBuilder.CodeRoot+"/Art/Models/Sea1Props/";
        public const string MaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_Sea1Gull.mat";

        public static string Refresh()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name != "World") continue;
                var log = new StringBuilder();
                Install(scene,go.transform,log);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Sea1 wildlife.");
                AssetDatabase.SaveAssets();
                return log.ToString();
            }
            throw new InvalidOperationException("Sea1 World root is missing.");
        }

        public static void Install(Scene scene,Transform world,StringBuilder log)
        {
            var boat=Sea1Builder.InScene<BoatBody>(scene);
            var source=Sea1Builder.InScene<WaterSource>(scene);
            string root=Directory.GetParent(Application.dataPath).FullName;
            if(boat==null || source==null)throw new InvalidOperationException("Wildlife needs the current boat and water.");
            Mesh gull=ImportBird(root,"Sea1Gull",725);
            Mesh tern=ImportBird(root,"Sea1Tern",650);
            Mesh cormorant=ImportBird(root,"Sea1Cormorant",700);
            Mesh folded=ImportBird(root,"Sea1GullPerched",710);
            Shader shader=Shader.Find("MyVrGame/Sea1Gull");
            if(shader==null)throw new InvalidOperationException("Missing original coastal plumage shader.");
            var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material==null)
            {
                material=new Material(shader) { name="M_Sea1Gull", enableInstancing=true };
                AssetDatabase.CreateAsset(material,MaterialPath);
            }
            Transform existing=world.Find("CoastalWildlife");
            if (existing!=null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var go=new GameObject("CoastalWildlife");
            go.transform.SetParent(world,false);
            var window=go.AddComponent<CoastalWildlifeWindow>();
            window.Configure(boat.transform,Sea1Builder.Start,Sea1Builder.RouteDir);
            var wildlife=go.AddComponent<Sea1Wildlife>();
            BuilderUtil.SetRef(wildlife,"window",window);
            BuilderUtil.SetRef(wildlife,"gullMesh",gull);
            BuilderUtil.SetRef(wildlife,"ternMesh",tern);
            BuilderUtil.SetRef(wildlife,"cormorantMesh",cormorant);
            BuilderUtil.SetRef(wildlife,"perchedGullMesh",folded);
            BuilderUtil.SetRef(wildlife,"gullMaterial",material);
            var so=new SerializedObject(wildlife);
            so.FindProperty("seaLevel").floatValue=source.LevelY;
            var perches=CoastalPerchBuilder.Build(world,go.transform,log);
            if(perches.Count<2)throw new InvalidOperationException("Fewer than two stable perches found on the real coast render meshes.");
            var anchors=so.FindProperty("perches");
            anchors.arraySize=perches.Count;
            for(int i=0;i<perches.Count;i++)anchors.GetArrayElementAtIndex(i).objectReferenceValue=perches[i];
            var keepouts=so.FindProperty("flightKeepouts");
            var pillars=new List<Vector4>();
            foreach (string name in Quest3ArtBuilder.SeaRocks)
                AddFlightKeepout(pillars,world.Find(name),source.LevelY);
            AddFlightKeepout(pillars,world.Find("CoastDressing/KeeperSplitStack"),source.LevelY);
            AddFlightKeepout(pillars,world.Find("HomeHouse"),source.LevelY);
            AddFlightKeepout(pillars,world.Find("Beacon_Lighthouse"),source.LevelY);
            var reference=world.Find("ReferenceCoast");
            if(reference!=null)
            {
                // Do not replace the two authored gull perches: add the real new shoreline to route safety.
                AddFlightKeepout(pillars,reference.Find("Keeper headland"),source.LevelY);
                AddFlightKeepout(pillars,reference.Find("Ivory lighthouse and keeper cottage"),source.LevelY);
            }
            keepouts.arraySize=pillars.Count;
            for (int i=0;i<pillars.Count;i++) keepouts.GetArrayElementAtIndex(i).vector4Value=pillars[i];

            so.ApplyModifiedPropertiesWithoutUndo();
            var excluded=new List<Vector4>();
            foreach(string n in Quest3ArtBuilder.SeaRocks)AddFlightKeepout(excluded,world.Find(n),source.LevelY-20f);
            AddFlightKeepout(excluded,world.Find("Beacon_Lighthouse"),source.LevelY-20f);
            AddFlightKeepout(excluded,world.Find("CoastDressing/KeeperSplitStack"),source.LevelY-20f);
            excluded.Add(new Vector4(Sea1Builder.Reef.x,Sea1Builder.Reef.z,7.4f,0f));
            excluded.Add(new Vector4(Sea1Builder.Lighthouse.x,Sea1Builder.Lighthouse.z,16.0f,0f));
            excluded.Add(new Vector4(Sea1Builder.JettyTip.x,Sea1Builder.JettyTip.z,9.6f,0f));
            excluded.Add(new Vector4(Sea1Builder.HousePosition.x,Sea1Builder.HousePosition.z,14.0f,0f));
            if(reference!=null)
            {
                var port=ReferenceCoastBuilder.Arch; var harbor=ReferenceCoastBuilder.Hamlet; var keeper=ReferenceCoastBuilder.Keeper;
                excluded.Add(new Vector4(port.x,port.z,12f,0f));
                excluded.Add(new Vector4(harbor.x,harbor.z,10f,0f));
                excluded.Add(new Vector4(keeper.x,keeper.z,15f,0f));
            }
            InstallDolphin(scene,go.transform,window,source,excluded,root,log);
            log.AppendLine($"Sea1 wildlife: gull, tern, cormorant and dolphin; bird pool {Sea1Wildlife.MaxBirds}, {perches.Count} mesh-verified rock perches, camera + bow gates, shoreline exclusion and separate deep-water encounters.");
        }

        private static Mesh ImportBird(string root,string name,int budget)
        {
            string path=SpeciesModelRoot+name+".fbx";
            byte[] donor=File.ReadAllBytes(Path.Combine(root,"Art/models/export/"+name+".fbx"));
            string into=Path.Combine(root,path);
            if(!File.Exists(into)||!new ReadOnlySpan<byte>(donor).SequenceEqual(File.ReadAllBytes(into)))
            {
                File.WriteAllBytes(into,donor);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var mesh=model!=null?model.GetComponentInChildren<MeshFilter>(true)?.sharedMesh:null;
            if(mesh==null || mesh.colors.Length!=mesh.vertexCount || mesh.triangles.Length/3>budget)
                throw new InvalidOperationException("Missing bird plumage or over budget: "+name);
            return mesh;
        }

        private static void InstallDolphin(Scene scene,Transform parent,CoastalWildlifeWindow window,WaterSource water,List<Vector4> noWater,string root,StringBuilder log)
        {
            const string path=SceneBuilder.CodeRoot+"/Art/Models/Sea1Props/Sea1Dolphin.fbx";
            const string materialPath=SceneBuilder.CodeRoot+"/Art/Materials/M_Sea1Dolphin.mat";
            byte[] donor=File.ReadAllBytes(Path.Combine(root,"Art/models/export/Sea1Dolphin.fbx"));
            string destination=Path.Combine(root,path);
            if (!File.Exists(destination) || !new ReadOnlySpan<byte>(donor).SequenceEqual(File.ReadAllBytes(destination)))
            {
                File.WriteAllBytes(destination,donor);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Mesh mesh=model!=null?model.GetComponentInChildren<MeshFilter>(true)?.sharedMesh:null;
            Shader shader=Shader.Find("MyVrGame/Sea1Dolphin");
            if (mesh==null || shader==null || mesh.bounds.size.z < 2.6f || mesh.colors.Length!=mesh.vertexCount)
                throw new InvalidOperationException("The dolphin mesh must keep its original pigments and +Z forward metre scale.");
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null)
            {
                material=new Material(shader){name="M_Sea1Dolphin"};
                AssetDatabase.CreateAsset(material,materialPath);
            }
            var host=new GameObject("OneDolphin");
            host.transform.SetParent(parent,false);
            var art=new GameObject("DolphinModel");
            art.transform.SetParent(host.transform,false);
            art.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=art.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.enabled=false;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var splash=new GameObject("DolphinContact");
            splash.transform.SetParent(host.transform,false);
            var spray=splash.AddComponent<ParticleSystem>();
            spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=spray.main;
            main.playOnAwake=false;
            main.loop=false;
            main.maxParticles=32;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=.78f;
            var e=spray.emission;e.enabled=false;
            var shape=spray.shape;shape.enabled=false;
            var col=spray.colorOverLifetime;
            col.enabled=true;
            var fade=new Gradient();
            fade.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                         new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(.61f,.48f),new GradientAlphaKey(0f,1f)});
            col.color=fade;
            var r=splash.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(OarFeedbackBuilder.SplashMaterialPath);
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            var leap=host.AddComponent<Sea1Dolphin>();
            BuilderUtil.SetRef(leap,"window",window);
            BuilderUtil.SetRef(leap,"water",water);
            BuilderUtil.SetRef(leap,"ripples",Sea1Builder.InScene<WaterRipples>(scene));
            BuilderUtil.SetRef(leap,"animal",renderer);
            BuilderUtil.SetRef(leap,"spray",spray);
            var setup=new SerializedObject(leap);
            var blocked=setup.FindProperty("waterKeepouts");
            blocked.arraySize=noWater.Count;
            for(int i=0;i<noWater.Count;i++)blocked.GetArrayElementAtIndex(i).vector4Value=noWater[i]+new Vector4(0,0,2.6f,0);
            setup.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"Dolphin: {mesh.triangles.Length/3} tris, one shared model, at most one encounter per section and genuine wet entry/exit.");
        }

        private static void AddFlightKeepout(List<Vector4> pillars,Transform feature,float level)
        {
            if (feature==null) return;
            bool found=false;
            Bounds bounds=default;
            foreach (var renderer in feature.GetComponentsInChildren<Renderer>(true))
            {
                if (!found) { bounds=renderer.bounds; found=true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!found || bounds.max.y<level+4f) return;
            float radius=new Vector2(bounds.extents.x,bounds.extents.z).magnitude;
            pillars.Add(new Vector4(bounds.center.x,bounds.center.z,radius,bounds.max.y+1.25f));
        }

    }
}
