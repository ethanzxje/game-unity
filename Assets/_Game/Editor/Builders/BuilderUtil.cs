using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Helpers every builder uses: folders, load-or-create assets, checked SerializedObject wiring.</summary>
    public static class BuilderUtil
    {
        /// <summary>Null when the baked six-face strip is usable; otherwise why it is not (error colour, black face).
        /// The black-face limit assumes a day sky: night presets need a relative threshold.</summary>
        public static string CubeFault(Texture2D pixels)
        {
            int face = pixels.height;
            if (pixels.width != face * 6) return "Reflection is not a six-face strip.";
            Color32[] all = pixels.GetPixels32();
            int errors = 0;
            var sum = new double[6];
            for (int i = 0; i < all.Length; i++)
            {
                Color32 c = all[i];
                if (c.b > 235 && ((c.r > 244 && c.g < 27) || (c.g > 244 && c.r < 27)) && ++errors > 12)
                {
                    return "Reflection contains Unity shader-error pixels.";
                }
                sum[(i % pixels.width) / face] += (c.r * .2126 + c.g * .7152 + c.b * .0722) / 255.0;
            }
            for (int f = 0; f < 6; f++)
            {
                if (sum[f] / (face * face) < .04) return "Reflection face " + f + " rendered black.";
            }
            return null;
        }

        /// <summary>Only prune a builder's dedicated mesh folder after saving. Dependencies include inactive renderers.</summary>
        internal static int SaveAndPruneMeshes(Scene scene, string folder, string suffix)
        {
            AssetDatabase.SaveAssets();
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save " + scene.path);
            var keep = new HashSet<string>(AssetDatabase.GetDependencies(scene.path));
            int removed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (keep.Contains(path) || !path.EndsWith(suffix + ".asset", StringComparison.Ordinal)) continue;
                if (!AssetDatabase.DeleteAsset(path)) throw new InvalidOperationException("Could not remove " + path);
                removed++;
            }
            return removed;
        }

        /// <summary>Use only the full geometry for contact, planting, wind roots and shoreline maps.</summary>
        public static bool IsLodCopy(string name) =>
            name.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("_LOD3", StringComparison.OrdinalIgnoreCase);

        /// <summary>Create <paramref name="folder"/> (and parents) through the AssetDatabase so it gets a .meta.</summary>
        public static void EnsureFolder(string folder)
        {
            folder = folder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            int slash = folder.LastIndexOf('/');
            if (slash <= 0)
            {
                throw new ArgumentException($"Folder '{folder}' must be under Assets/.");
            }
            string parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        /// <summary>Load the asset at <paramref name="path"/>, or create it (ScriptableObject) when missing.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>
        /// Set a serialized object reference; throws on a wrong property name or a missing (null) value instead of
        /// wiring a silent null that the component would then ignore.
        /// </summary>
        public static void SetRef(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            if (value == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name}.{property}: value is missing (asset not found?).");
            }
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{property}'.");
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Set a serialized string field; throws on a wrong property name.</summary>
        public static void SetString(UnityEngine.Object target, string property, string value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{property}'.");
            }
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Throw when any open scene has unsaved changes (a builder must never discard the user's work).</summary>
        public static void RefuseDirtyScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.isDirty)
                {
                    throw new InvalidOperationException(
                        $"Scene '{s.path}' has unsaved changes: save or discard them first (ask the user).");
                }
            }
        }
    }
}
