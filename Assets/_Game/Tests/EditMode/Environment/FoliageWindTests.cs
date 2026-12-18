using System.IO;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    // 04-art-direction.md "Sea1 Showcase", vegetation: vertex wind on the shared water clock; trunks stay rooted.
    public class FoliageWindTests
    {
        private const string ShaderPath = "Assets/_Game/Art/Shaders/ReferenceCoast.shader";

        [Test]
        public void SwayWeight_ZeroAtGroundFullAtReach()
        {
            Assert.AreEqual(0f, FoliageWind.SwayWeight(0f), 1e-6f);
            Assert.AreEqual(0f, FoliageWind.SwayWeight(-2f), 1e-6f);
            Assert.AreEqual(1f, FoliageWind.SwayWeight(FoliageWind.ReachHeight), 1e-6f);
            Assert.AreEqual(1f, FoliageWind.SwayWeight(40f), 1e-6f);
            Assert.That(FoliageWind.SwayWeight(6f), Is.GreaterThan(FoliageWind.SwayWeight(3f)));
        }

        [Test]
        public void EncodeAlpha_UnbakedMeshStaysStill()
        {
            Assert.AreEqual(255, FoliageWind.EncodeAlpha(0f));
            Assert.AreEqual(0f, FoliageWind.DecodeAlpha(1f), 1e-6f);
            Assert.AreEqual(1f, FoliageWind.DecodeAlpha(FoliageWind.EncodeAlpha(1f) / 255f), 1e-6f);
        }

        [Test]
        public void Offset_IsZeroWithoutWeightAndBoundedWithIt()
        {
            for (float t = 0f; t < 60f; t += 0.37f)
            {
                Vector2 p = new Vector2(t * 1.3f, -t);
                Assert.AreEqual(0f, FoliageWind.Offset(p, 0f, t).magnitude, 1e-6f);
                Assert.That(FoliageWind.Offset(p, 1f, t).magnitude, Is.LessThanOrEqualTo(FoliageWind.MaxSway * Mathf.Sqrt(1f + .25f * .25f) + 1e-5f));
            }
        }

        [Test]
        public void Offset_MeanOverACommonPeriodIsNearZero()
        {
            // No drift: the crown sways about its rest pose. 60 s holds whole cycles of all three terms.
            Vector2 sum = Vector2.zero;
            const int n = 3000;
            for (int i = 0; i < n; i++) sum += FoliageWind.Offset(new Vector2(3f, 7f), 1f, i * 60f / n);
            Assert.That((sum / n).magnitude, Is.LessThan(FoliageWind.MaxSway * 0.05f));
        }

        [Test]
        public void Periods_DivideTheWaterClockWrap()
        {
            // A period that does not divide the 600 s wrap makes every tree jump once per wrap.
            foreach (float period in new[] { FoliageWind.BendPeriod, FoliageWind.FlutterPeriod, FoliageWind.GustPeriod })
            {
                float cycles = WaterTime.WrapSeconds / period;
                Assert.AreEqual(Mathf.Round(cycles), cycles, 1e-4f, period + " s");
            }
            Vector2 p = new Vector2(12f, -4f);
            Assert.AreEqual(FoliageWind.Offset(p, 1f, 0f).x, FoliageWind.Offset(p, 1f, WaterTime.WrapSeconds).x, 1e-3f);
        }

        [Test]
        public void Shader_UsesTheSameWindConstants()
        {
            string hlsl = File.ReadAllText(ShaderPath);
            StringAssert.Contains("#pragma shader_feature_local_vertex _COAST_WIND", hlsl);
            StringAssert.Contains("#define COAST_WIND_MAX_SWAY .10", hlsl);
            StringAssert.Contains("#define COAST_WIND_BEND_PERIOD 4.0", hlsl);
            StringAssert.Contains("#define COAST_WIND_FLUTTER_PERIOD 2.5", hlsl);
            StringAssert.Contains("#define COAST_WIND_GUST_PERIOD 30.0", hlsl);
            StringAssert.Contains("#define COAST_WIND_PHASE .35", hlsl);
            StringAssert.Contains("1.0-a.c.a", hlsl);
        }
    }
}
