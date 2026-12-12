using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water" (rebuild 2026-12-12, decision log): one premultiplied-alpha surface with a
    // Beer-Lambert body over the baked depth, an opaque fallback toggle, no depth / opaque texture; looping spectrum
    // ripples; world cubemap reflection; rough-surface Fresnel; glint and body from the same slope statistics.
    public sealed class WaterMaterialTests
    {
        private const string ShaderPath = "Assets/_Game/Art/Shaders/Water.shader";

        private static Material Load(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/" + name + ".mat");
            Assert.IsNotNull(m, name + " missing (run the scene builder)");
            return m;
        }

        private static string Source() => System.IO.File.ReadAllText(ShaderPath);

        [Test]
        public void WaterShader_Compiles_AndHasTheXrAllowlistedName()
        {
            Material m = Load("M_Water");
            Assert.AreEqual("MyVrGame/Water", m.shader.name);
            Assert.IsTrue(m.shader.isSupported);
        }

        [Test]
        public void TransparentMaterial_IsPremultiplied_WithoutZWrite_AndPaletteColors()
        {
            // Changed 2026-12-12 (rebuild): SrcAlpha -> One. The absorption body and the additive glint are written as
            // premultiplied colour. Palette one step lighter at the same hue (user request 2026-12-12).
            Material m = Load("M_Water");
            Assert.AreEqual(1f, m.GetFloat("_SrcBlend"), "One (premultiplied)");
            Assert.AreEqual(10f, m.GetFloat("_DstBlend"));
            Assert.AreEqual(0f, m.GetFloat("_ZWrite"));
            Assert.IsFalse(m.IsKeywordEnabled("_WATER_OPAQUE"));
            Color shallow = new Color32(0x71, 0xBC, 0xAC, 0xFF);
            Color deep = new Color32(0x26, 0x6B, 0x6D, 0xFF);
            Assert.AreEqual(shallow.r, m.GetColor("_ShallowColor").r, 1e-3f);
            Assert.AreEqual(shallow.g, m.GetColor("_ShallowColor").g, 1e-3f);
            Assert.AreEqual(deep.g, m.GetColor("_DeepColor").g, 1e-3f);
            Assert.AreEqual(deep.b, m.GetColor("_DeepColor").b, 1e-3f);
        }

        [Test]
        public void Absorption_IsRedFirst_AndBedOnlyVisibleInTheShallows()
        {
            Vector4 k = Load("M_Water").GetVector("_Absorption");
            Assert.That(k.x, Is.InRange(1.2f, 1.8f), "red");
            Assert.That(k.y, Is.InRange(0.45f, 0.75f), "green");
            Assert.That(k.z, Is.InRange(0.75f, 1.15f), "blue");
            var kv = new Vector3(k.x, k.y, k.z);
            Assert.Greater(WaterAbsorption.BedVisibility(kv, 0.5f, 0.5f), 0.3f);
            Assert.Less(WaterAbsorption.BedVisibility(kv, 2f, 0.5f), 0.1f);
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
            var mask = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_BoatWaterMask.mat");
            Assert.IsNotNull(mask, "M_BoatWaterMask (BoatBuilder)");
            Assert.Greater(mask.renderQueue, 2000, "after the opaque boat, paddle and hands");
            Assert.Less(mask.renderQueue, Load("M_Water_Opaque").renderQueue);
            Assert.Less(mask.renderQueue, Load("M_Water").renderQueue);
        }

        [Test]
        public void Materials_UseNoDepthOrOpaqueTexture()
        {
            string src = Source();
            StringAssert.DoesNotContain("_CameraDepthTexture", src);
            StringAssert.DoesNotContain("_CameraOpaqueTexture", src);
            StringAssert.DoesNotContain("SampleSceneDepth", src);
        }

        // Replaces the old roughness-ramp test (2026-12-12 rebuild): roughness now comes from slope-variance
        // bookkeeping. Cox-Munk light wind (1-2 m/s): total mean-square slope 0.008-0.013, calm patches 2-3x lower.
        [Test]
        public void SlopeStatistics_MatchCoxMunkLightWind()
        {
            Material m = Load("M_Water");
            Vector4 v = m.GetVector("_SlopeVar"); // per axis: A, B, micro, Gerstner
            Vector4 w = m.GetVector("_WindPatchVar");
            float meanScale = 0.5f * (w.x + w.y);
            float total = 2f * ((v.x + v.y + v.z) * meanScale + v.w);
            Assert.That(total, Is.InRange(0.008f, 0.013f), "total mean-square slope");
            Assert.That(Mathf.Sqrt(total * 0.5f), Is.InRange(0.06f, 0.085f), "per-axis RMS slope");
            Assert.That(w.y / w.x, Is.InRange(2f, 3f), "calm patches 2-3x lower");
            Assert.Greater(w.z, 0f, "lanes are rougher");
        }

        [Test]
        public void SunSpecularAndFresnel_AreSoftAndPhysical()
        {
            // User reports 2026-12-12 ("candy gloss", "white blobs"): soft peak 0.45-0.6 LDR.
            Material m = Load("M_Water");
            Assert.That(m.GetFloat("_FresnelF0"), Is.InRange(0.018f, 0.025f), "water F0 ~0.02 (IOR 1.33)");
            Vector4 s = m.GetVector("_SunSpec");
            Assert.That(s.y, Is.InRange(0.45f, 0.6f), "glint soft max (LDR): sparkles, never a white blob");
            Assert.That(s.x, Is.InRange(0.25f, 1.2f), "glint intensity");
            Assert.That(m.GetVector("_ReflectionParams").x, Is.InRange(0.5f, 1f), "reflection weight");
        }

        [Test]
        public void Shader_UsesRoughSurfaceFresnel_OnTheGeometricAndMacroNormal()
        {
            string src = Source();
            StringAssert.Contains("exp(-2.69 * sigmaF) / (1.0 + 22.7 * sigmaF * sqrt(sigmaF))", src, "Bruneton fit");
            StringAssert.Contains("half ndvF = saturate(dot(nF, V));", src, "Fresnel n.v from the geometric + macro normal");
            StringAssert.DoesNotContain("_RoughnessParams", src, "no hard-coded distance roughness ramp");
        }

        [Test]
        public void Body_IsLitByRealIrradiance_NeverSelfLit()
        {
            // Night presets: the body must follow the scene light (main light + ambient), no fixed palette output; and it
            // is a volume, not shaded per ripple facet (user report "candy", 2026-12-12).
            string src = Source();
            StringAssert.Contains("GetMainLight()", src);
            StringAssert.Contains("SampleSH(", src);
            StringAssert.DoesNotContain("_BodyLight", src, "no wrap / crest term on the detail normal");
            foreach (string line in src.Split('\n'))
            {
                if (line.Contains("(\"") || line.TrimStart().StartsWith("//") || line.Contains(" _ShallowColor;") ||
                    line.Contains(" _DeepColor;") || line.Contains(" _FoamColor;") || line.Contains(" _BedColor;"))
                {
                    continue; // property block, comments, CBUFFER declarations
                }
                if (Regex.IsMatch(line, @"_(DeepColor|ShallowColor|FoamColor|BedColor)\b"))
                {
                    StringAssert.Contains("irr", line, "palette colour used without irradiance: " + line.Trim());
                }
            }
        }

        [Test]
        public void RippleArrays_AreAstc4x4TextureArraysWithMips()
        {
            foreach (string n in new[] { "T_WaterRippleA", "T_WaterRippleB" })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath("Assets/_Game/Art/Textures/Water/" + n + ".png");
                Assert.IsNotNull(imp, n);
                Assert.AreEqual(TextureImporterShape.Texture2DArray, imp.textureShape, n);
                Assert.IsTrue(imp.mipmapEnabled, n + " mips (VR shimmer)");
                Assert.IsFalse(imp.sRGBTexture, n + " linear slopes");
                Assert.AreEqual(TextureImporterFormat.ASTC_4x4, imp.GetPlatformTextureSettings("Android").format, n);
            }
            var a = AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/_Game/Art/Textures/Water/T_WaterRippleA.png");
            Assert.IsNotNull(a);
            Assert.AreEqual(RippleSpectrum.LagoonCascadeA.frames, a.depth);
            Assert.IsNull(AssetImporter.GetAtPath("Assets/_Game/Art/Textures/Water/T_WaterNormalA.png"), "old scrolling maps removed");
        }

        [Test]
        public void ShaderShading_DoesNotTouchTheWaveParityInclude()
        {
            // The look pass may read the wave result but the Gerstner math stays in WaterWaves.hlsl only.
            string src = Source();
            StringAssert.Contains("#include \"WaterWaves.hlsl\"", src);
            StringAssert.DoesNotContain("sincos(", src);
        }

        [Test]
        public void RippleUvs_AreNotDomainWarped()
        {
            // Replaces "RippleLayers_AreWarpedAgainstTiling" (user report 2026-12-12: the macro UV warp smeared the
            // ripples into marble swirls). The macro layer may only modulate amplitude / roughness and add its own slope.
            string src = Source();
            StringAssert.DoesNotContain("_WarpParams", src);
            StringAssert.DoesNotContain("float2 pw", src);
            StringAssert.Contains("float2 q0 = p - flow", src, "ripple UVs from the plain position (+ flow advection)");
            Vector4 rot = Load("M_Water").GetVector("_RippleRot");
            float degA = Mathf.Atan2(rot.y, rot.x) * Mathf.Rad2Deg;
            float degB = Mathf.Atan2(rot.w, rot.z) * Mathf.Rad2Deg;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(degA, degB)) % 90f, Is.InRange(20f, 70f), "cascades not axis-aligned to each other");
            float ratio = Load("M_Water").GetVector("_RippleBParams").x / Load("M_Water").GetVector("_RippleAParams").x;
            Assert.Greater(Mathf.Abs(ratio - Mathf.Round(ratio)), 0.1f, "non-integer tile ratio");
        }

        [Test]
        public void Animations_RepeatAtTheWaterTimeWrap()
        {
            Material m = Load("M_Water");
            foreach (string n in new[] { "_RippleAParams", "_RippleBParams" })
            {
                Vector4 v = m.GetVector(n); // frames, frames per second
                float loops = WaterTime.WrapSeconds * v.w / v.z;
                Assert.AreEqual(Mathf.Round(loops), loops, 1e-3f, n + " loop divides 600 s");
            }
            Vector4 macro = m.GetVector("_MacroParams"); // drift in z, w
            Assert.AreEqual(Mathf.Round(macro.z * WaterTime.WrapSeconds), macro.z * WaterTime.WrapSeconds, 1e-3f, "_MacroParams drift u");
            Assert.AreEqual(Mathf.Round(macro.w * WaterTime.WrapSeconds), macro.w * WaterTime.WrapSeconds, 1e-3f, "_MacroParams drift v");
            float period = m.GetFloat("_FlowPeriod");
            Assert.AreEqual(0f, WaterTime.WrapSeconds % period, 1e-4f, "flow phase period divides the wrap");
        }

        [Test]
        public void WorldReflection_IsAssigned_WithoutTouchingTheSceneCubemap()
        {
            Material m = Load("M_Water");
            Assert.IsNotNull(m.GetTexture("_WorldReflection"), "KarstPlaceholderBuilder bakes and assigns it");
            Assert.IsTrue(m.IsKeywordEnabled("_WATER_WORLD_REFL"));
            Assert.IsTrue(m.IsKeywordEnabled("_WATER_REFL_STRETCH"), "Medium+ use the 3-tap vertical smear");
            Vector4 min = m.GetVector("_WorldReflBoxMin"), max = m.GetVector("_WorldReflBoxMax");
            Assert.Less(min.x, -50f);
            Assert.Greater(max.z, 50f);
            string builder = System.IO.File.ReadAllText("Assets/_Game/Editor/Builders/KarstPlaceholderBuilder.cs");
            StringAssert.DoesNotContain("customReflectionTexture =", builder, "the sky owns RenderSettings' cubemap");
        }

        // Open sea (user request 2026-12-12: no ground, only the middle of the sea): no visible bed asset, and the
        // baked depth is deep everywhere the texture reaches (clamped edges included), with no shore foam.
        [Test]
        public void OpenSea_NoBedAssets_AndDeepEverywhere()
        {
            foreach (string path in new[]
            {
                "Assets/_Game/Data/Water/LagoonBed.asset", "Assets/_Game/Art/Textures/Water/T_LagoonBed.png",
                "Assets/_Game/Art/Textures/Water/T_LagoonCaustics.png", "Assets/_Game/Art/Materials/M_LagoonBed.mat",
            })
            {
                Assert.IsNull(AssetDatabase.LoadMainAssetAtPath(path), path + " should be gone (run the scene builder)");
            }
            var lagoon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Water/T_WaterLagoon.asset");
            Assert.IsNotNull(lagoon, "T_WaterLagoon missing (run the scene builder)");
            foreach (Vector2 uv in new[] { new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one, new Vector2(0f, 1f), new Vector2(1f, 0f) })
            {
                Color c = lagoon.GetPixelBilinear(uv.x, uv.y);
                Assert.Less(c.r, -20f, "bed height at " + uv + ": deep water (no shallows, no bank)");
                Assert.Greater(c.g, 100f, "shore distance at " + uv + ": no shore foam");
            }
            Assert.Less(WaterAbsorption.BedVisibility(new Vector3(1.5f, 0.6f, 0.95f), 20f, 0.5f), 1e-4f, "not see-through");
        }

        // User request 2026-12-12: no white / green / brown strings of leaves and flecks drifting on the current lane.
        [Test]
        public void CurrentLane_HasNoDriftingLeavesOrFlecks()
        {
            foreach (string name in new[] { "M_WaterLeaf", "M_WaterLeafMoss", "M_WaterLeafWood", "M_WaterFleck" })
            {
                Assert.IsNull(AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Materials/" + name + ".mat"),
                    name + " should be gone (run the scene builder)");
            }
            foreach (string scene in new[] { "Assets/_Game/Scenes/RowingPool.unity", "Assets/_Game/Scenes/Sea1.unity" })
            {
                if (System.IO.File.Exists(scene))
                {
                    // "leafMoss" is a serialized field of WaterLeaves: present only if the component is in the scene.
                    StringAssert.DoesNotContain("leafMoss:", System.IO.File.ReadAllText(scene), scene + " has WaterLeaves");
                }
            }
        }
    }
}
