using System.IO;
using MyVrGame.EditorTools.Builders;
using UnityEditor;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    public class Sea1ShowcaseWaterTests
    {
        private const string ShaderPath = "Assets/_Game/Art/Shaders/Sea1Pelagic.shader";

        [Test]
        public void RoughFresnel_IsTwoPercentAtNormalIncidence_AndRisesToGrazing()
        {
            Assert.That(Sea1ShowcaseWater.RoughFresnel(1f, 0f), Is.EqualTo(0.0204f).Within(0.0005f));
            Assert.That(Sea1ShowcaseWater.RoughFresnel(0f, 0f), Is.EqualTo(1f).Within(1e-4f));
            float previous = 0f;
            for (float c = 1f; c >= 0f; c -= 0.05f)
            {
                float f = Sea1ShowcaseWater.RoughFresnel(c, 0.004f);
                Assert.That(f, Is.GreaterThanOrEqualTo(previous - 1e-6f), "reflectance must rise toward grazing");
                previous = f;
            }
        }

        [Test]
        public void RoughFresnel_RoughnessLowersGrazingMirror()
        {
            // Unresolved slopes keep a grazing pixel from becoming a perfect mirror (horizon must not flash white).
            Assert.That(Sea1ShowcaseWater.RoughFresnel(0f, 0.01f), Is.LessThan(0.95f));
            Assert.That(Sea1ShowcaseWater.RoughFresnel(0.9f, 0.01f),
                Is.EqualTo(Sea1ShowcaseWater.RoughFresnel(0.9f, 0f)).Within(0.002f));
        }

        [Test]
        public void ReflectionStrip_RejectsSingleBlackOrShaderErrorFaceBeforeImport()
        {
            var strip = new Texture2D(48, 8, TextureFormat.RGB24, false);
            try
            {
                var pixels = new Color32[48 * 8];
                System.Array.Fill(pixels, new Color32(120, 134, 150, 255));
                strip.SetPixels32(pixels);
                Assert.IsNull(BuilderUtil.CubeFault(strip));
                var face = new Color32[64];
                strip.SetPixels32(24, 0, 8, 8, face);
                StringAssert.Contains("black", BuilderUtil.CubeFault(strip));
                System.Array.Fill(face, new Color32(255, 0, 255, 255));
                strip.SetPixels32(24, 0, 8, 8, face);
                StringAssert.Contains("shader-error", BuilderUtil.CubeFault(strip));
            }
            finally { Object.DestroyImmediate(strip); }
        }

        [Test]
        public void CoastDistance_ResolvesTheFoamBandToFourCentimetres()
        {
            float previous = -1f;
            for (int cm = 0; cm <= 215; cm++)
            {
                float metres = cm * .01f;
                float sample = Sea1ShelvesBuilder.EncodeShore(metres) / 255f;
                float decoded = sample * sample * Sea1ShelvesBuilder.MaxShoreDistance;
                Assert.GreaterOrEqual(decoded, previous);
                Assert.AreEqual(metres, decoded, .04f);
                previous = decoded;
            }
            Assert.AreEqual(255, Sea1ShelvesBuilder.EncodeShore(100f));
        }

        [TestCase(Sea1ShelvesBuilder.ReferenceAtlasPath)]
        [TestCase(Sea1ShelvesBuilder.SandFilmPath)]
        public void ShoreData_UsesFilteredCloseUpMips(string path)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.IsNotNull(tex);
            Assert.AreEqual(TextureFormat.ASTC_4x4, tex.format);
            Assert.Greater(tex.mipmapCount, 1);
            Assert.AreEqual(TextureWrapMode.Clamp, tex.wrapMode);
        }

        [Test]
        public void FoamCoverage_IsFullAtTheRock_AndZeroBeyondMaximumReach()
        {
            foreach (float surge in new[] { -0.3f, 0f, 0.1f, 0.4f })
            {
                Assert.That(Sea1ShowcaseWater.FoamCoverage(0f, surge), Is.EqualTo(1f).Within(1e-5f));
                Assert.That(Sea1ShowcaseWater.FoamCoverage(Sea1ShowcaseWater.FoamMaxReach + 0.01f, surge), Is.EqualTo(0f));
            }
        }

        [Test]
        public void FoamReach_GrowsWithTheRisingSwell()
        {
            Assert.That(Sea1ShowcaseWater.FoamReach(-1f), Is.EqualTo(Sea1ShowcaseWater.FoamReachCalm).Within(1e-5f));
            Assert.That(Sea1ShowcaseWater.FoamReach(0.3f), Is.GreaterThan(Sea1ShowcaseWater.FoamReach(0f)));
            Assert.That(Sea1ShowcaseWater.FoamReach(5f), Is.EqualTo(Sea1ShowcaseWater.FoamMaxReach).Within(1e-5f));
            Assert.That(Sea1ShowcaseWater.FoamCoverage(1f, 0.3f), Is.GreaterThan(Sea1ShowcaseWater.FoamCoverage(1f, -0.2f)));
        }

        [Test]
        public void CausticEnvelope_OnlyLightsTheShallows()
        {
            Assert.That(Sea1ShowcaseWater.CausticEnvelope(0f), Is.EqualTo(0f));
            Assert.That(Sea1ShowcaseWater.CausticEnvelope(Sea1ShowcaseWater.CausticMaxDepth), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(Sea1ShowcaseWater.CausticEnvelope(10f), Is.EqualTo(0f));
            Assert.That(Sea1ShowcaseWater.CausticEnvelope(0.6f), Is.GreaterThan(Sea1ShowcaseWater.CausticEnvelope(2.5f)));
            for (float d = 0f; d < 6f; d += 0.1f)
                Assert.That(Sea1ShowcaseWater.CausticEnvelope(d), Is.InRange(0f, 1f));
        }

        [Test]
        public void ShapeCaustic_KeepsTheMeanAndCutsContrastBy30Percent()
        {
            float mean = Sea1ShowcaseWater.CausticMean;
            Assert.AreEqual(mean, Sea1ShowcaseWater.ShapeCaustic(mean), 1e-6f);
            float peak = 1f;
            Assert.AreEqual((peak - mean) * 0.7f, Sea1ShowcaseWater.ShapeCaustic(peak) - mean, 1e-5f);
            Assert.That(Sea1ShowcaseWater.ShapeCaustic(0f), Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void ReflectionWeight_CapOnlyTouchesGrazingAngles()
        {
            // Up to 75 degrees from the normal the physical Fresnel is untouched.
            float c75 = Mathf.Cos(75f * Mathf.Deg2Rad);
            Assert.AreEqual(Sea1ShowcaseWater.RoughFresnel(c75, .0018f), Sea1ShowcaseWater.ReflectionWeight(c75, .0018f), 1e-6f);
            Assert.AreEqual(Sea1ShowcaseWater.FresnelCap, Sea1ShowcaseWater.ReflectionWeight(0f, 0f), 1e-6f);
            Assert.That(Sea1ShowcaseWater.FresnelCap, Is.LessThan(.5f), "teal body colour dominates even at grazing");
        }

        [Test]
        public void Shader_UsesTheSameShowcaseConstants()
        {
            string hlsl = File.ReadAllText(ShaderPath);
            StringAssert.Contains("#pragma shader_feature_local_fragment _SEA1_SHOWCASE", hlsl);
            StringAssert.Contains("WATER_TWO_PI * (t / 600.0)", hlsl);
            StringAssert.Contains("ShowcaseWeb(q,loop*float4(108,93,68,60))", hlsl);
            StringAssert.Contains("ShowcaseWeb(r,loop*float4(137,118,86,76))", hlsl);
            StringAssert.Contains("SAMPLE_TEXTURE2D_GRAD(_Bathymetry", hlsl);
            StringAssert.Contains("SAMPLE_TEXTURE2D_GRAD(_SandFilm", hlsl);
            StringAssert.Contains("SAMPLE_TEXTURE2D_GRAD(_BedGrain", hlsl);
            StringAssert.Contains("#define SHOWCASE_FOAM_CALM .55", hlsl);
            StringAssert.Contains("#define SHOWCASE_FOAM_SURGE 1.6", hlsl);
            StringAssert.Contains("#define SHOWCASE_CAUSTIC_FREQ 9.0", hlsl);
            StringAssert.Contains("smoothstep(.08,.4,d)*exp(-d*.55)*(1.0-smoothstep(3.2,4.3,d))", hlsl);
            string shared = File.ReadAllText("Assets/_Game/Art/Shaders/Sea1Surface.hlsl");
            StringAssert.Contains("Sea1Surface.hlsl", hlsl);
            StringAssert.Contains("Sea1Surface.hlsl", File.ReadAllText("Assets/_Game/Art/Shaders/GallerySea.shader"));
            StringAssert.Contains("sqrt(c*c+variance*(1.0-c*c))", shared);
            StringAssert.Contains("#define SHOWCASE_FRESNEL_CAP .42", shared);
            StringAssert.Contains("#define SHOWCASE_CAUSTIC_CONTRAST .7", hlsl);
            StringAssert.Contains("min(fresnel,SHOWCASE_FRESNEL_CAP)", hlsl);
        }
    }
}
