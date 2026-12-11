using NUnit.Framework;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water: Reflection": at the 0.9 m seated eye the exact Fresnel of water is ~20 % at 3 m,
    // ~50 % at 8 m, ~90 % at 50 m; a rough surface never reaches the mirror value (Bruneton et al. 2010).
    public sealed class WaterOpticsTests
    {
        private static float CosAt(float distance) => 0.9f / UnityEngine.Mathf.Sqrt(distance * distance + 0.81f);

        [Test]
        public void ExactFresnel_AtTheSeatedEye_MatchesTheResearchNumbers()
        {
            Assert.AreEqual(0.02f, WaterOptics.ExactFresnel(1f), 0.001f);
            Assert.AreEqual(0.20f, WaterOptics.ExactFresnel(CosAt(3f)), 0.05f, "3 m");
            Assert.AreEqual(0.50f, WaterOptics.ExactFresnel(CosAt(8f)), 0.08f, "8 m");
            Assert.AreEqual(0.90f, WaterOptics.ExactFresnel(CosAt(50f)), 0.05f, "50 m");
        }

        [Test]
        public void EffectiveFresnel_SmoothIsSchlick_RoughIsLowerAtGrazing()
        {
            float c = CosAt(30f);
            float schlick = 0.02f + 0.98f * UnityEngine.Mathf.Pow(1f - c, 5f);
            Assert.AreEqual(schlick, WaterOptics.EffectiveFresnel(c, 0f), 1e-5f);
            Assert.Less(WaterOptics.EffectiveFresnel(c, 0.07f), WaterOptics.EffectiveFresnel(c, 0.03f));
            Assert.Less(WaterOptics.EffectiveFresnel(c, 0.07f), 0.8f, "light-wind water is not a mirror at 30 m");
            Assert.AreEqual(0.02f, WaterOptics.EffectiveFresnel(1f, 0.07f), 1e-5f, "normal incidence unchanged");
        }

        [Test]
        public void EffectiveFresnel_NearTheBoat_StaysSmall()
        {
            // V2 over the side (0-5 m): the reflection is a small part of the colour there (2-10 %); the body dominates.
            Assert.Less(WaterOptics.EffectiveFresnel(CosAt(1f), 0.03f), 0.06f);
            Assert.Less(WaterOptics.EffectiveFresnel(CosAt(2f), 0.03f), 0.10f);
        }

        [Test]
        public void SubPixelVariance_KeepsTheTotalConstant()
        {
            const float var = 0.0019f;
            Assert.AreEqual(0f, WaterOptics.SubPixelVariance(var, 0.001f, 0.03f, 0.25f), 1e-7f, "near: all in the normal");
            Assert.AreEqual(var, WaterOptics.SubPixelVariance(var, 0.2f, 0.03f, 0.25f), 1e-7f, "far: all in roughness");
            float mid = WaterOptics.SubPixelVariance(var, 0.02f, 0.03f, 0.25f);
            Assert.That(mid, Is.InRange(0f, var));
        }

        [Test]
        public void Alpha_FollowsTheSlopeVariance()
        {
            Assert.AreEqual(0.1f, WaterOptics.Alpha(0.0707107f), 1e-4f);
        }
    }
}
