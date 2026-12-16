using MyVrGame.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // Sky (SkyBuilder + TimeOfDayBuilder): the gradient skybox with a relit cloud mask within the Quest texture budget,
    // and a horizon color equal to the fog color so the far water melts into the sky (04-art-direction.md "Mist").
    public sealed class SkyMaterialTests
    {
        private const string SkyPath = "Assets/_Game/Art/Materials/M_Sky.mat";
        private const string CloudPath = "Assets/_Game/Art/Textures/Sky/Sky_CloudMask.png";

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
        public void SkyShader_HasEveryPropertyTheEnvironmentWriterSets()
        {
            Shader s = Sky().shader;
            foreach (string name in EnvironmentWriter.PropertyNames)
            {
                Assert.GreaterOrEqual(s.FindPropertyIndex(name), 0, name);
            }
            Assert.IsTrue(s.keywordSpace.FindKeyword(EnvironmentWriter.StarsKeyword).isValid, "_STARS");
            Assert.IsTrue(s.keywordSpace.FindKeyword(EnvironmentWriter.CloudsKeyword).isValid, "_CLOUDS");
            Assert.IsTrue(s.keywordSpace.FindKeyword(EnvironmentWriter.PhotoCloudsKeyword).isValid, "_CLOUDS_PHOTO");
        }

        [Test]
        public void CloudLayer_IsOn_WithTheCloudMask()
        {
            Material m = Sky();
            Assert.IsTrue(m.IsKeywordEnabled("_CLOUDS"));
            Texture cube = m.GetTexture("_CloudMask");
            Assert.IsNotNull(cube);
            Assert.AreEqual(CloudPath, AssetDatabase.GetAssetPath(cube));
            Assert.Greater(m.GetFloat("_CloudFade"), 0.01f, "clouds must fade out before the horizon");
        }

        [Test]
        public void CloudMask_IsWithinTheQuestBudget_AndLinear()
        {
            var ti = AssetImporter.GetAtPath(CloudPath) as TextureImporter;
            Assert.IsNotNull(ti);
            Assert.AreEqual(TextureImporterShape.TextureCube, ti.textureShape);
            Assert.IsFalse(ti.mipmapEnabled);
            Assert.IsFalse(ti.sRGBTexture, "density/shading are data, not colors");
            TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden);
            Assert.LessOrEqual(android.maxTextureSize, 1024);
            Assert.AreEqual(TextureImporterFormat.ASTC_6x6, android.format);
        }

        [Test]
        public void SunGlow_PointsAboveTheHorizon()
        {
            Vector4 d = Sky().GetVector("_SunDirection");
            Assert.Greater(d.y, 0f);
            Assert.AreEqual(1f, new Vector3(d.x, d.y, d.z).magnitude, 1e-3f);
        }

        // RowingGame's sunset (user request 2026-12-12): the photo cloud layer is the Sunset HDRI on the Quest import
        // (cube, no mips, <= 1024 per face). ASTC 4x4 on Android since the world look pass (2026-12-15): 6x6 on RGBM
        // showed blocks in the clouds; 4x4 = 1 B/texel, 6 MB per cube, one cube loaded per scene.
        [Test]
        public void PhotoClouds_UseTheSunsetHdri_WithinTheQuestBudget()
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_Sky.mat");
            Assert.IsNotNull(m, "M_Sky missing (run the scene builder)");
            const string hdri = "Assets/_Game/Art/Textures/Sky/Sky_Sunset.exr";
            Assert.AreEqual(hdri, AssetDatabase.GetAssetPath(m.GetTexture("_CloudCube")));
            var ti = (TextureImporter)AssetImporter.GetAtPath(hdri);
            Assert.AreEqual(TextureImporterShape.TextureCube, ti.textureShape);
            Assert.IsFalse(ti.mipmapEnabled);
            TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden);
            Assert.LessOrEqual(android.maxTextureSize, 1024);
            Assert.AreEqual(TextureImporterFormat.ASTC_4x4, android.format);
        }
    }
}
