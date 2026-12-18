using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    // Keep the shared models/prefabs untouched. All appearances are scene-local references on
    // the real mesh renderers; the new wood maps carry albedo and relief/roughness independently.
    public static class MarineWoodFinishBuilder
    {
        public const string MapRoot=SceneBuilder.CodeRoot+"/Art/Textures/Sea1Slate/";
        public const string WoodShader="MyVrGame/MarineWood";
        const string MatRoot=ReferenceCoastBuilder.MaterialRoot+"/MarineTimber";
        const string OldBoatMaterialRoot=SceneBuilder.CodeRoot+"/Art/Materials/Quest3/RowBoatEdit1/";
        const string Prefix="M_GiltWood_";

        public static int DressBoat(Transform visual)
        {
            var hull=LampRoomBuilder.FindDeep(visual,"RB2_Boat");
            if(hull==null)throw new InvalidOperationException("No original playable boat hull to finish.");
            int slots=0;
            foreach(var r in hull.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats=r.sharedMaterials;
                bool changed=false;
                for(int i=0;i<mats.Length;i++)
                {
                    var existing=mats[i];
                    if(existing==null)continue;
                    string name=existing.name;
                    string stock;
                    if(name=="RB2_WoodIn" || (name.StartsWith(Prefix,StringComparison.Ordinal)&&name.EndsWith("_RB2_WoodIn",StringComparison.Ordinal)))
                        stock="RB2_WoodIn";
                    else if(name=="RB2_Wood" || (name.StartsWith(Prefix,StringComparison.Ordinal)&&name.EndsWith("_RB2_Wood",StringComparison.Ordinal)))
                        stock="RB2_Wood";
                    else continue;
                    var original=AssetDatabase.LoadAssetAtPath<Material>(OldBoatMaterialRoot+stock+".mat");
                    if(original==null)throw new InvalidOperationException("Missing original atlas "+stock);
                    string id="Boat_"+r.name+"_"+stock;
                    mats[i]=Material(id,1,original,visual.worldToLocalMatrix*r.localToWorldMatrix,
                        stock=="RB2_WoodIn"?new Vector4(.58f,0f,.14f,.034f):new Vector4(.55f,0f,.68f,.028f));
                    changed=true;slots++;
                }
                if(!changed)continue;
                r.sharedMaterials=mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            if(slots==0)throw new InvalidOperationException("The original boat wood slots were not found.");
            return slots;
        }

        public static int DressDock(Transform root)
        {
            if(root==null)return 0;
            int slots=0;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool changed=false;
                var mats=r.sharedMaterials;
                var source=PrefabUtility.GetCorrespondingObjectFromSource(r);
                var authored=source!=null?source.sharedMaterials:null;
                for(int i=0;i<mats.Length;i++)
                {
                    // Sea1ModelFinishBuilder already put its calmer-grain copy here: keep it (code review, finish2).
                    if(mats[i]!=null&&mats[i].name.StartsWith(Sea1ModelFinishBuilder.Prefix,StringComparison.Ordinal))continue;
                    var original=authored!=null&&i<authored.Length?authored[i]:mats[i];
                    if(original==null)continue;
                    string n=original.name;
                    if(n.StartsWith(Prefix+"Dock_",StringComparison.Ordinal) ||
                        n.StartsWith("M_GiltMatteDock_",StringComparison.Ordinal))continue;
                    if(n.IndexOf("Wood",StringComparison.OrdinalIgnoreCase)<0 &&
                        n.IndexOf("Timber",StringComparison.OrdinalIgnoreCase)<0)continue;

                    // The existing dock atlas has correct plank direction and natural seams.
                    // Preserve its established albedo, normal and metallic/roughness inputs.
                    // Only lower the local dry film/gloss; do not lay a second crossing detail grid on it.
                    string id="M_GiltMatteDock_"+original.name;
                    string path=MatRoot+"/"+id+".mat";
                    var matte=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(matte==null)
                    {
                        matte=new Material(original){name=id};
                        AssetDatabase.CreateAsset(matte,path);
                    }
                    else matte.CopyPropertiesFromMaterial(original);
                    if(matte.HasProperty("_Smoothness"))
                        matte.SetFloat("_Smoothness",Mathf.Min(.59f,original.GetFloat("_Smoothness")*.82f));
                    if(matte.HasProperty("_BumpScale"))
                        matte.SetFloat("_BumpScale",original.GetFloat("_BumpScale")*.91f);
                    EditorUtility.SetDirty(matte);
                    mats[i]=matte;
                    changed=true;slots++;
                }
                if(!changed)continue;
                r.sharedMaterials=mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            return slots;
        }

        internal static string RefreshDocks()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene sea=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if(!sea.isLoaded)sea=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Single);
            foreach(var root in sea.GetRootGameObjects())
            {
                if(root.name!="World")continue;
                int replaced=DressDock(root.transform.Find("Jetty"))+DressDock(root.transform.Find("HomeJetty"));
                if(replaced==0)throw new InvalidOperationException("No original playable pier atlas to reapply.");
                if(!EditorSceneManager.SaveScene(sea))throw new InvalidOperationException("Cannot save the authored pier finish.");
                AssetDatabase.SaveAssets();
                return $"Matte original atlas on {replaced} dock material slots.";
            }
            throw new InvalidOperationException("Missing Sea1 World.");
        }

        public static Material Hamlet()
            => Material("Hamlet_Timber",2,null,Matrix4x4.identity,new Vector4(0f,.72f,.34f,.035f));

        public static Material Cottage()
            => Material("Keeper_Cottage",4,null,Matrix4x4.identity,new Vector4(0f,1f,0f,.024f));

        public static Material Catwalk()
            => Material("Catwalk_Timber",2,null,Matrix4x4.identity,new Vector4(0f,.46f,.43f,.033f));

        // No wet band: the boat floor sits under the 0.54 m wet line and turned teal (art review craft2).
        internal static Material Joinery()
        {
            var m=Material("Joinery",2,null,Matrix4x4.identity,new Vector4(0f,.96f,0f,.012f));
            m.SetFloat("_WoodCalm",.7f);
            return m;
        }

        private static Material Material(string name,float mode,Material historic,Matrix4x4 frame,Vector4 finish)
        {
            BuilderUtil.EnsureFolder(MatRoot);
            var m=AssetDatabase.LoadAssetAtPath<Material>(MatRoot+"/"+Prefix+name+".mat");
            if(m==null)
            {
                var shader=Shader.Find(WoodShader);
                if(shader==null)throw new InvalidOperationException("The marine timber shader failed to import.");
                m=new Material(shader){name=Prefix+name};
                AssetDatabase.CreateAsset(m,MatRoot+"/"+m.name+".mat");
            }
            // After a second authoring run, the local finish itself contains the original atlas.
            string tex=historic!=null && historic.HasProperty("_HistoricMap")?"_HistoricMap":"_BaseMap";
            var historicAtlas=historic!=null && historic.HasProperty(tex)?historic.GetTexture(tex):null;
            if(historicAtlas!=null)
            {
                m.SetTexture("_HistoricMap",historicAtlas);
                m.SetTextureScale("_HistoricMap",historic.GetTextureScale(tex));
                m.SetTextureOffset("_HistoricMap",historic.GetTextureOffset(tex));
            }
            else finish.x=0;
            m.SetTexture("_WoodColor",LoadMap("MarineWoodColor.png",true,TextureImporterFormat.ASTC_4x4));
            m.SetTexture("_WoodData",LoadMap("MarineWoodDetail.png",false,TextureImporterFormat.ASTC_4x4));
            m.SetVector("_FrameX",frame.GetRow(0));
            m.SetVector("_FrameY",frame.GetRow(1));
            m.SetVector("_FrameZ",frame.GetRow(2));
            m.SetFloat("_WoodMode",mode);
            m.SetVector("_WoodProfile",finish);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture2D LoadMap(string filename,bool srgb,TextureImporterFormat format)
        {
            string path=MapRoot+filename;
            if(!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing authored timber map "+path);
            var android=importer.GetPlatformTextureSettings("Android");
            if(importer.sRGBTexture!=srgb || importer.wrapMode!=TextureWrapMode.Repeat || !importer.mipmapEnabled ||
                importer.filterMode!=FilterMode.Trilinear || importer.anisoLevel!=8 || importer.alphaSource!=TextureImporterAlphaSource.None ||
                !android.overridden || android.format!=format || android.maxTextureSize!=1024)
            {
                importer.sRGBTexture=srgb;
                importer.wrapMode=TextureWrapMode.Repeat;
                importer.mipmapEnabled=true;
                importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=8;
                importer.alphaSource=TextureImporterAlphaSource.None;
                android.overridden=true;android.format=format;android.maxTextureSize=1024;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
