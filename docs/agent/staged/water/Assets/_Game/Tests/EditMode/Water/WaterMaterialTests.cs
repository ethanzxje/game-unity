using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water: Color" and the open question "Water transparency on Quest": one alpha-blended surface
    // with baked depth tint, plus a material toggle for an opaque fallback; no depth / opaque texture needed.
    public sealed class WaterMaterialTests
    {
        private static Material Load(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/" + name + ".mat");
            Assert.IsNotNull(m, name + " missing (run the scene builder)");
            return m;
        }

        [Test]
        public void WaterShader_Compiles_AndHasTheXrAllowlistedName()
        {
            Material m = Load("M_Water");
            Assert.AreEqual("MyVrGame/Water", m.shader.name);
            Assert.IsTrue(m.shader.isSupported);
        }

        [Test]
        public void TransparentMaterial_IsAlphaBlended_WithoutZWrite_AndPaletteColors()
        {
            Material m = Load("M_Water");
            Assert.AreEqual(5f, m.GetFloat("_SrcBlend"));
            Assert.AreEqual(10f, m.GetFloat("_DstBlend"));
            Assert.AreEqual(0f, m.GetFloat("_ZWrite"));
            Assert.IsFalse(m.IsKeywordEnabled("_WATER_OPAQUE"));
            Color shallow = new Color32(0x5F, 0xB3, 0xA1, 0xFF);
            Color deep = new Color32(0x1F, 0x5C, 0x5E, 0xFF);
            Assert.AreEqual(shallow.r, m.GetColor("_ShallowColor").r, 1e-3f);
            Assert.AreEqual(shallow.g, m.GetColor("_ShallowColor").g, 1e-3f);
            Assert.AreEqual(deep.b, m.GetColor("_DeepColor").b, 1e-3f);
            Assert.AreEqual(0.5f, m.GetVector("_DepthRange").x, 1e-5f, "shallow colour at <= 0.5 m");
            Assert.AreEqual(3f, m.GetVector("_DepthRange").y, 1e-5f, "deep colour beyond 3 m");
        }

        [Test]
        public void OpaqueFallbackMaterial_UsesTheKeywordAndOpaqueBlend()
        {
            Material m = Load("M_Water_Opaque");
            Assert.IsTrue(m.IsKeywordEnabled("_WATER_OPAQUE"));
            Assert.AreEqual(1f, m.GetFloat("_SrcBlend"));
            Assert.AreEqual(0f, m.GetFloat("_DstBlend"));
            Assert.AreEqual(1f, m.GetFloat("_ZWrite"));
            Assert.Less(m.renderQueue, 2500);
        }

        [Test]
        public void Materials_UseNoDepthOrOpaqueTexture()
        {
            string src = System.IO.File.ReadAllText("Assets/_Game/Art/Shaders/Water.shader");
            StringAssert.DoesNotContain("_CameraDepthTexture", src);
            StringAssert.DoesNotContain("_CameraOpaqueTexture", src);
            StringAssert.DoesNotContain("SampleSceneDepth", src);
        }

        // Anti "plastic" look (2026-12-12): water must not be a mirror far away nor a lacquer near, and the sun glint is
        // soft-clamped (04-art-direction "Specular": visible at low sun, never blinding).
        [Test]
        public void Roughness_StaysInTheWaterRange_AndGrowsWithDistance()
        {
            Vector4 r = Load("M_Water").GetVector("_RoughnessParams");
            Assert.That(r.x, Is.InRange(0.08f, 0.2f), "near roughness: < 0.08 = mirror-sharp plastic sheen");
            Assert.That(r.y, Is.InRange(0.25f, 0.5f), "far roughness: faded detail normals must turn into roughness");
            Assert.Greater(r.y, r.x, "far water is rougher than near water");
            Assert.That(r.z, Is.GreaterThanOrEqualTo(0f));
            Assert.Greater(r.w, r.z, "far ramp end beyond its start");
            Vector4 v = Load("M_Water").GetVector("_RoughnessVar");
            Assert.That(v.x, Is.InRange(0f, 0.5f), "wind-patch variation keeps roughness positive");
            Assert.That(r.x * (1f - v.x), Is.GreaterThanOrEqualTo(0.06f), "calm patches never become a perfect mirror");
        }

        [Test]
        public void SunSpecularAndFresnel_AreSoftClampedAndPhysical()
        {
            Material m = Load("M_Water");
            Assert.That(m.GetFloat("_FresnelF0"), Is.InRange(0.018f, 0.025f), "water F0 ~0.02 (IOR 1.33)");
            Vector4 s = m.GetVector("_SunSpec");
            Assert.That(s.y, Is.InRange(0.3f, 0.8f), "glint soft max (LDR): never a white blob");
            Assert.That(s.x, Is.InRange(0.25f, 2f), "glint intensity");
            Assert.That(m.GetVector("_ReflectionParams").x, Is.InRange(0.5f, 1f), "sky reflection weight");
            Vector4 b = m.GetVector("_BodyLight");
            Assert.Less(b.x, b.y, "the body is lit by the detailed normal (wrap min < max)");
            Assert.That(b.x, Is.InRange(0.5f, 1f));
            Assert.That(b.y, Is.InRange(1f, 1.3f));
        }

        [Test]
        public void WaterNormalMaps_UseAstc4x4OnAndroid()
        {
            foreach (string n in new[] { "T_WaterNormalA", "T_WaterNormalB" })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath("Assets/_Game/Art/Textures/Water/" + n + ".png");
                Assert.IsNotNull(imp, n);
                Assert.AreEqual(TextureImporterType.NormalMap, imp.textureType, n);
                Assert.IsTrue(imp.mipmapEnabled, n + " mips (VR shimmer)");
                Assert.AreEqual(TextureImporterFormat.ASTC_4x4, imp.GetPlatformTextureSettings("Android").format, n);
            }
        }

        [Test]
        public void ShaderShading_DoesNotTouchTheWaveParityInclude()
        {
            // The look pass may read the wave result (crest factor) but the Gerstner math stays in WaterWaves.hlsl only.
            string src = System.IO.File.ReadAllText("Assets/_Game/Art/Shaders/Water.shader");
            StringAssert.Contains("#include \"WaterWaves.hlsl\"", src);
            StringAssert.DoesNotContain("sincos(", src);
        }

        [Test]
        public void NormalMapDrift_RepeatsAtTheWaterTimeWrap()
        {
            foreach (string n in new[] { "_NormalAParams", "_NormalBParams" })
            {
                Vector4 v = Load("M_Water").GetVector(n);
                Assert.AreEqual(Mathf.Round(v.y * WaterTime.WrapSeconds), v.y * WaterTime.WrapSeconds, 1e-3f, n + " drift u");
                Assert.AreEqual(Mathf.Round(v.z * WaterTime.WrapSeconds), v.z * WaterTime.WrapSeconds, 1e-3f, n + " drift v");
            }
            Vector4 macro = Load("M_Water").GetVector("_MacroParams"); // drift in z, w
            Assert.AreEqual(Mathf.Round(macro.z * WaterTime.WrapSeconds), macro.z * WaterTime.WrapSeconds, 1e-3f, "_MacroParams drift u");
            Assert.AreEqual(Mathf.Round(macro.w * WaterTime.WrapSeconds), macro.w * WaterTime.WrapSeconds, 1e-3f, "_MacroParams drift v");
            float period = Load("M_Water").GetFloat("_FlowPeriod");
            Assert.AreEqual(0f, WaterTime.WrapSeconds % period, 1e-4f, "flow phase period divides the wrap");
        }
    }
}
