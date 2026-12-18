using System.Text;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Puts the Quest pipeline asset (<see cref="MobileAssetPath"/>) on the Medium (default) tier of 09-performance.md
    /// "Quality tiers". The player chooses the eye scale. Keep the shared pipeline at native resolution.
    /// </summary>
    public static class RenderQualityBuilder
    {
        public const string MobileAssetPath = "Assets/Settings/Mobile_RPAsset.asset";
        public const int Msaa = 4;
        public const float ShadowDistance = 25f;
        public const int ShadowCascades = 1;

        public static void Build(StringBuilder log)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MobileAssetPath);
            if (asset == null)
            {
                throw new System.InvalidOperationException("missing " + MobileAssetPath);
            }
            var so = new SerializedObject(asset);
            Property(so, "m_MSAA").intValue = Msaa;
            Property(so, "m_RenderScale").floatValue = 1f;
            Property(so, "m_ShadowDistance").floatValue = ShadowDistance;
            Property(so, "m_ShadowCascadeCount").intValue = ShadowCascades;
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                AssetDatabase.SaveAssetIfDirty(asset);
            }
            log.AppendLine($"render quality: {MobileAssetPath} MSAA {Msaa}x, scale 1, shadows {ShadowDistance} m x {ShadowCascades} cascade");
        }

        private static SerializedProperty Property(SerializedObject so, string name)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null)
            {
                throw new System.InvalidOperationException($"{MobileAssetPath}: no {name} (URP version changed?)");
            }
            return p;
        }
    }
}
