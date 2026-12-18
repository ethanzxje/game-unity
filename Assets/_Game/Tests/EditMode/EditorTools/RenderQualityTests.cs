using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Tests
{
    /// <summary>09-performance.md "Quality tiers", Mobile at default Quest resolution.</summary>
    public class RenderQualityTests
    {
        [Test]
        public void MobilePipelineAsset_IsOnTheMediumTier()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RenderQualityBuilder.MobileAssetPath);
            Assert.IsNotNull(asset);
            var so = new SerializedObject(asset);
            Assert.AreEqual(4, so.FindProperty("m_MSAA").intValue, "MSAA");
            Assert.AreEqual(1f, so.FindProperty("m_RenderScale").floatValue, .001f, "Mobile eye scale");
            Assert.AreEqual(25f, so.FindProperty("m_ShadowDistance").floatValue, 0.01f, "shadow distance, m");
            Assert.AreEqual(1, so.FindProperty("m_ShadowCascadeCount").intValue, "cascades");
        }

        [Test]
        public void QuestRig_UsesCompositorSharpeningAndNativeMsaa()
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/XRRig.prefab");
            var eye = System.Array.Find(rig.GetComponentsInChildren<Camera>(true), c => c.name == "CenterEyeAnchor");
            Assert.IsTrue(eye.allowMSAA);
            Assert.IsFalse(eye.allowDynamicResolution);
            var ovr = System.Array.Find(rig.GetComponentsInChildren<Component>(true), c => c && c.GetType().Name == "OVRManager");
            var sharpen = new SerializedObject(ovr).FindProperty("_sharpenType");
            Assert.AreEqual("Normal", sharpen.enumNames[sharpen.enumValueIndex]);
        }

        [TestCase(Sea1GroundCoverBuilder.AtlasPath)]
        [TestCase(Sea1FoliageBuilder.SprayPath)]
        [TestCase(Sea1ModelFinishBuilder.TextureRoot + "/WH_Post_Albedo.png")]
        [TestCase(Sea1ModelFinishBuilder.TextureRoot + "/WH_Timber_Albedo.png")]
        [TestCase(Quest3ArtBuilder.ModelsRoot + "/WoodHouse/Textures/WH_Rope_Albedo.png")]
        [TestCase(Quest3ArtBuilder.ModelsRoot + "/WoodHouse/Textures/WH_RoofTile_Albedo.png")]
        public void ThinDetail_UsesFilteredMipmaps(string path)
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.IsTrue(texture.mipmapEnabled);
            Assert.AreEqual(FilterMode.Trilinear, texture.filterMode);
            Assert.GreaterOrEqual(texture.anisoLevel, 4);
        }
    }
}
