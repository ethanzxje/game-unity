using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // Sky ported from RowingGame (SkyBuilder): gradient skybox + one cloud cubemap within the Quest texture budget, and
    // a horizon color equal to the fog color so the far water melts into the sky (04-art-direction.md "Mist").
    public sealed class SkyMaterialTests
    {
        private const string SkyPath = "Assets/_Game/Art/Materials/M_Sky.mat";
        private const string CloudPath = "Assets/_Game/Art/Textures/Sky/Sky_Sunset.exr";

        private static Material Sky()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            Assert.IsNotNull(m, "M_Sky missing (run the scene builder)");
            return m;
        }

        [Test]
        public void SkyShader_Compiles_AndHasTheXrAllowlistedName()
        {
            Material m = Sky();
            Assert.AreEqual("MyVrGame/SkyGradient", m.shader.name);
            Assert.IsTrue(m.shader.isSupported);
        }

        [Test]
        public void CloudLayer_IsOn_WithTheSunsetCubemap()
        {
            Material m = Sky();
            Assert.IsTrue(m.IsKeywordEnabled("_CLOUDS"));
            Texture cube = m.GetTexture("_CloudCube");
            Assert.IsNotNull(cube);
            Assert.AreEqual(CloudPath, AssetDatabase.GetAssetPath(cube));
            Assert.Greater(m.GetFloat("_CloudFade"), 0.01f, "clouds must fade out before the horizon");
        }

        [Test]
        public void CloudCubemap_IsWithinTheQuestBudget()
        {
            var ti = AssetImporter.GetAtPath(CloudPath) as TextureImporter;
            Assert.IsNotNull(ti);
            Assert.AreEqual(TextureImporterShape.TextureCube, ti.textureShape);
            Assert.IsFalse(ti.mipmapEnabled);
            TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden);
            Assert.LessOrEqual(android.maxTextureSize, 1024);
            Assert.AreEqual(TextureImporterFormat.ASTC_6x6, android.format);
        }

        [Test]
        public void SkyReflection_IsBakedAsASmallCubemap()
        {
            // Bug: without it the water reflected Unity's default blue sky under the dusk sky (no lighting data).
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/_Game/Art/Textures/Sky/SkyReflection_RowingPool.png");
            Assert.IsNotNull(cube, "SkyReflection missing (run the scene builder)");
            Assert.LessOrEqual(cube.width, 128);
        }

        [Test]
        public void SunGlow_PointsAboveTheHorizon()
        {
            Vector4 d = Sky().GetVector("_SunDirection");
            Assert.Greater(d.y, 0f);
            Assert.AreEqual(1f, new Vector3(d.x, d.y, d.z).magnitude, 1e-3f);
        }
    }
}
