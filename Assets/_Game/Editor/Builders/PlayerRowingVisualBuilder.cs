using System;
using System.IO;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Installs only the player-facing visuals on the existing XR and boat prefabs.</summary>
    public static class PlayerRowingVisualBuilder
    {
        public const string ModelDir = SceneBuilder.CodeRoot + "/Art/Models/PlayerRowing";
        public const string OarModel = ModelDir + "/RowingOars.fbx";
        public const string AshName = "RowingOarAsh";
        public const string LeatherName = "RowingOarLeather";
        public const string LeftWristName = "WristOnly_Left";
        public const string RightWristName = "WristOnly_Right";

        public static string WristPath(string side) => ModelDir + "/PlayerWrist_" + side + ".fbx";

        public static void ImportModels()
        {
            BuilderUtil.EnsureFolder(ModelDir);
            string project = Directory.GetParent(Application.dataPath).FullName;
            foreach (string file in new[]{"RowingOars.fbx","PlayerWrist_L.fbx","PlayerWrist_R.fbx"})
            {
                string assetPath = ModelDir+"/"+file;
                string from = Path.Combine(project,"Art/models/export",file);
                string to = Path.Combine(project,assetPath);
                if (!File.Exists(from))
                {
                    throw new FileNotFoundException("Run Art/blender/rowing_visuals.py before the player-rig builder.",from);
                }
                byte[] authored = File.ReadAllBytes(from);
                if (!File.Exists(to) || !new ReadOnlySpan<byte>(authored).SequenceEqual(File.ReadAllBytes(to)))
                {
                    File.WriteAllBytes(to,authored);
                    AssetDatabase.ImportAsset(assetPath,ImportAssetOptions.ForceSynchronousImport);
                }
            }
        }

        public static string Refresh()
        {
            BuilderUtil.RefuseDirtyScenes();
            ImportModels();
            var log = new StringBuilder();
            GameObject rig = PrefabUtility.LoadPrefabContents(SceneBuilder.RigPrefabPath);
            try
            {
                InstallHands(rig.transform,rig.GetComponent<InputGateway>());
                if (!PrefabUtility.SaveAsPrefabAsset(rig,SceneBuilder.RigPrefabPath,out bool saved) || !saved)
                    throw new InvalidOperationException("Could not update the wrist-only XR prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rig);
            }

            GameObject boat = PrefabUtility.LoadPrefabContents(BoatBuilder.PrefabPath);
            try
            {
                BoatSeat seat = boat.GetComponentInChildren<BoatSeat>(true);
                Transform legs = seat != null ? seat.transform.Find("BoatPovLegs") : null;
                if (legs != null) Object.DestroyImmediate(legs.gameObject);
                OarVisual old = boat.GetComponent<OarVisual>();
                if (old != null) Object.DestroyImmediate(old);
                var left = Require(boat.transform,"Oar_Left").GetComponent<OarBody>();
                var right = Require(boat.transform,"Oar_Right").GetComponent<OarBody>();
                InstallOars(boat.transform,left,right,log);
                BowLanternBuilder.Install(Require(boat.transform, "Boat"));
                if (!PrefabUtility.SaveAsPrefabAsset(boat,BoatBuilder.PrefabPath,out bool saved) || !saved)
                    throw new InvalidOperationException("Could not update the player boat visual prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(boat);
            }
            AssetDatabase.SaveAssets();
            log.AppendLine("Player POV: articulated hands with short knit cuffs.");
            return log.ToString();
        }

        public static void InstallHands(Transform rig, InputGateway gateway)
        {
            PlayerWristHands wrists = rig.GetComponent<PlayerWristHands>();
            if (wrists == null) wrists = rig.gameObject.AddComponent<PlayerWristHands>();
            BuilderUtil.SetRef(wrists,"gateway",gateway);
            Material skin = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Game/Art/Materials/Quest3/Hands/HD_Hands.mat");
            if (skin == null) throw new InvalidOperationException("The project's hand material is unavailable.");
            // Tone down the original pack's strong gloss and embossed veins on a hand at seated-eye distance.
            Material wristSkin = MaterialFor("M_PlayerWristSkin",skin,new Color(.99f,.975f,.965f),.30f);
            wristSkin.SetFloat("_BumpScale",.22f);
            EditorUtility.SetDirty(wristSkin);
            Material end = MaterialFor("M_PlayerWristEnd",null,new Color(.245f,.37f,.395f),.17f);
            end.shader = Shader.Find("MyVrGame/WristFade");
            end.renderQueue = -1;
            InstallWrist(rig,wrists,"left","LeftHandVisual","L",LeftWristName,wristSkin,end);
            InstallWrist(rig,wrists,"right","RightHandVisual","R",RightWristName,wristSkin,end);
        }

        private static void InstallWrist(Transform rig,PlayerWristHands wrists,string field,
            string nativeName,string side,string chosenName,Material skin,Material end)
        {
            Transform native = Require(rig,nativeName);
            SkinnedMeshRenderer source = native.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (source == null) throw new InvalidOperationException(nativeName + " lacks a Meta hand skin.");
            string path = WristPath(side);
            var art = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (art == null) throw new InvalidOperationException("The wrist-only FBX is missing: "+path);
            Transform previous = rig.Find(chosenName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            GameObject obj = CreateHand(rig, art, chosenName, skin, end);
            obj.SetActive(false);
            BuilderUtil.SetRef(wrists,field+"Native",native);
            BuilderUtil.SetRef(wrists,field+"Source",source);
            BuilderUtil.SetRef(wrists,field+"Wrist",obj.transform);
            BuilderUtil.SetRef(wrists,field+"Open",Clip(path,"_Open"));
            BuilderUtil.SetRef(wrists,field+"Grip",Clip(path,"_Grip"));
        }

        internal static GameObject CreateHand(Transform rig, GameObject art, string chosenName, Material skin, Material end)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(art,rig.gameObject.scene);
            obj.name = chosenName;
            obj.transform.SetParent(rig,false);
            obj.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            obj.transform.localScale = Vector3.one;
            foreach (var renderer in obj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null || renderer.sharedMesh.subMeshCount != 2)
                    throw new InvalidOperationException("Wrist FBX must keep its skin and wrist end separate: "+art.name);
                renderer.sharedMaterials = new[]{skin,end};
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.updateWhenOffscreen = false;
            }
            // Player builds require an Animator on the sampled root even for these single-frame poses.
            if (!obj.TryGetComponent<Animator>(out _)) obj.AddComponent<Animator>();
            foreach (Animator animator in obj.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            return obj;
        }

        internal static AnimationClip Clip(string path,string suffix)
        {
            foreach (Object a in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (a is AnimationClip c && !c.name.StartsWith("__preview__",StringComparison.Ordinal)
                    && c.name.EndsWith(suffix,StringComparison.Ordinal)) return c;
            }
            throw new InvalidOperationException(path+" missing finger pose "+suffix);
        }

        public static void InstallOars(Transform root,OarBody left,OarBody right,StringBuilder log)
        {
            if (left == null || right == null) throw new InvalidOperationException("The existing oar bodies are required.");
            var art = AssetDatabase.LoadAssetAtPath<GameObject>(OarModel);
            if (art == null) throw new InvalidOperationException("Run the scoped player rowing art import first.");
            Mesh stock = Require(art.transform,AshName).GetComponent<MeshFilter>().sharedMesh;
            Mesh collar = Require(art.transform,LeatherName).GetComponent<MeshFilter>().sharedMesh;
            var src = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Game/Art/Materials/Quest3/RowBoatEdit1/RB2_Wood.mat");
            if (src == null) throw new InvalidOperationException("The project's boat wood is unavailable.");
            Material ash = MaterialFor("M_RowingOarAsh",src,new Color(.98f,.94f,.87f),.23f);
            Material leather = MaterialFor("M_RowingOarLeather",null,new Color(.34f,.22f,.145f),.18f);
            foreach (string legacy in new[]{"RB2_Oar_L","RB2_Oar_R"})
            {
                GameObject node = Require(root,legacy).gameObject;
                node.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(node);
            }
            foreach (OarBody body in new[]{left,right})
            {
                Transform existing = body.transform.Find("PlayerOarArt");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
                Transform mount = new GameObject("PlayerOarArt").transform;
                mount.SetParent(body.transform,false);
                AddMesh(mount,AshName,stock,ash);
                AddMesh(mount,LeatherName,collar,leather);
            }
            log.AppendLine("Both continuous ash oars mounted to their original physics shafts; one fitted leather at each lock.");
        }

        private static Transform Require(Transform root,string name)
        {
            Transform result = LampRoomBuilder.FindDeep(root,name);
            if (result == null) throw new InvalidOperationException(root.name+" missing "+name);
            return result;
        }

        private static Material MaterialFor(string name,Material template,Color tint,float smoothness)
        {
            string path = SceneBuilder.CodeRoot+"/Art/Materials/"+name+".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = template != null ? new Material(template)
                    : new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                material.name = name;
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetColor("_BaseColor",tint);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddMesh(Transform mount,string name,Mesh mesh,Material material)
        {
            var go = new GameObject(name) { layer = mount.parent.gameObject.layer };
            go.transform.SetParent(mount,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
