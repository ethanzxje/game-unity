using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Keep the original RB2 layout and masks, with a weathered copy of the two timber albedos.</summary>
    internal static class Sea1OriginalHullBuilder
    {
        public const string MaterialRoot=ReferenceCoastBuilder.MaterialRoot+"/OriginalHull";
        const string ArchivedMaps="Art/textures/RowBoatEdit1/original";

        public static int Restore(Transform visual)
        {
            var stockVisual=AssetDatabase.LoadAssetAtPath<GameObject>(ArtImportBuilder.RowboatVisualPrefab);
            var stockHull=stockVisual!=null?LampRoomBuilder.FindDeep(stockVisual.transform,"RB2_Boat"):null;
            var hull=LampRoomBuilder.FindDeep(visual,"RB2_Boat");
            if(stockHull==null || hull==null)throw new InvalidOperationException("The original playable RB2 hull did not import.");
            BuilderUtil.EnsureFolder(MaterialRoot);
            var authored=new Dictionary<string,MeshRenderer>();
            foreach(var r in stockHull.GetComponentsInChildren<MeshRenderer>(true))authored.Add(r.name,r);
            var copies=new Dictionary<Material,Material>();
            int slots=0;
            foreach(var r in hull.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!authored.TryGetValue(r.name,out var source))continue;
                var mats=source.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var stock=mats[i];
                    if(stock==null || !stock.name.StartsWith("RB2_",StringComparison.Ordinal))continue;
                    if(!copies.TryGetValue(stock,out var original))
                    {
                        original=Original(stock);
                        copies.Add(stock,original);
                    }
                    mats[i]=original;
                    slots++;
                }
                r.sharedMaterials=mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            if(slots==0)throw new InvalidOperationException("The first hull's LOD material slots were not found.");
            return slots;
        }

        static Material Original(Material stock)
        {
            string assetName="M_Sea1First_"+stock.name;
            string assetPath=MaterialRoot+"/"+assetName+".mat";
            var result=AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if(result==null)
            {
                result=new Material(stock){name=assetName};
                AssetDatabase.CreateAsset(result,assetPath);
            }
            else result.CopyPropertiesFromMaterial(stock);
            foreach(string property in new[]{"_BaseMap","_MainTex","_BumpMap","_MetallicGlossMap"})
            {
                if(!stock.HasProperty(property))continue;
                var shared=stock.GetTexture(property);
                if(shared==null)continue;
                result.SetTexture(property,OriginalMap(shared));
            }
            EditorUtility.SetDirty(result);
            return result;
        }

        static Texture OriginalMap(Texture shared)
        {
            string stockPath=AssetDatabase.GetAssetPath(shared);
            string name=Path.GetFileName(stockPath);
            bool timber = name == "RB2_Wood_Albedo.png" || name == "RB2_WoodIn_Albedo.png";
            string source=Path.GetFullPath((timber ? "Art/textures/Sea1Finish" : ArchivedMaps)+"/"+name);
            // The handle normal was never repainted and has no historic duplicate.
            if(!File.Exists(source) && name=="RB2_Handle_Normal.png")return shared;
            if(!File.Exists(source))throw new InvalidOperationException("Missing first-release boat map "+name);
            string local=MaterialRoot+"/"+name;
            byte[] bytes=File.ReadAllBytes(source);
            if(!File.Exists(local) || !new ReadOnlySpan<byte>(bytes).SequenceEqual(File.ReadAllBytes(local)))
            {
                File.WriteAllBytes(local,bytes);
                AssetDatabase.ImportAsset(local,ImportAssetOptions.ForceSynchronousImport);
                var original=(TextureImporter)AssetImporter.GetAtPath(stockPath);
                var imported=(TextureImporter)AssetImporter.GetAtPath(local);
                var settings=new TextureImporterSettings();
                original.ReadTextureSettings(settings);
                imported.SetTextureSettings(settings);
                imported.SetPlatformTextureSettings(original.GetDefaultPlatformTextureSettings());
                imported.SetPlatformTextureSettings(original.GetPlatformTextureSettings("Android"));
                imported.SetPlatformTextureSettings(original.GetPlatformTextureSettings("Standalone"));
                imported.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(local);
        }
    }
}
