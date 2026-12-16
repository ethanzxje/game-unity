using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Tests
{
    /// <summary>09-performance.md "Quality tiers", Medium (default): MSAA 2x, shadows 25 m with one cascade on Quest.</summary>
    public class RenderQualityTests
    {
        [Test]
        public void MobilePipelineAsset_IsOnTheMediumTier()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RenderQualityBuilder.MobileAssetPath);
            Assert.IsNotNull(asset);
            var so = new SerializedObject(asset);
            Assert.AreEqual(2, so.FindProperty("m_MSAA").intValue, "MSAA");
            Assert.AreEqual(25f, so.FindProperty("m_ShadowDistance").floatValue, 0.01f, "shadow distance, m");
            Assert.AreEqual(1, so.FindProperty("m_ShadowCascadeCount").intValue, "cascades");
        }
    }
}
