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
        public void WaterMaterials_DrawAfterTheBoatWaterMask()
        {
            // Bug: the water showed inside the open hull. The depth-only mask must be in the depth buffer before any
            // water material draws, and after the opaque boat and paddle (Geometry).
            var mask = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_BoatWaterMask.mat");
            Assert.IsNotNull(mask, "M_BoatWaterMask (BoatBuilder)");
            Assert.Greater(mask.renderQueue, 2000, "after the opaque boat, paddle and hands");
            Assert.Less(mask.renderQueue, Load("M_Water_Opaque").renderQueue);
            Assert.Less(mask.renderQueue, Load("M_Water").renderQueue);
        }

        [Test]
        public void Materials_UseNoDepthOrOpaqueTexture()
        {
            string src = System.IO.File.ReadAllText("Assets/_Game/Art/Shaders/Water.shader");
            StringAssert.DoesNotContain("_CameraDepthTexture", src);
            StringAssert.DoesNotContain("_CameraOpaqueTexture", src);
            StringAssert.DoesNotContain("SampleSceneDepth", src);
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
            float period = Load("M_Water").GetFloat("_FlowPeriod");
            Assert.AreEqual(0f, WaterTime.WrapSeconds % period, 1e-4f, "flow phase period divides the wrap");
        }
    }
}
