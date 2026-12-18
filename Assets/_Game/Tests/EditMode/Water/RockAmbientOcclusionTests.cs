using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Sea1 Showcase" Stone row: occluded joints in vertex colour.
    public class RockAmbientOcclusionTests
    {
        [Test]
        public void HemisphereDirection_AllUnitAndAboveTheSurface()
        {
            for (int i = 0; i < RockAmbientOcclusion.DefaultSamples; i++)
            {
                Vector3 d = RockAmbientOcclusion.HemisphereDirection(i, RockAmbientOcclusion.DefaultSamples);
                Assert.AreEqual(1f, d.magnitude, 1e-4f);
                Assert.That(d.y, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void Openness_OpenGround_IsOne()
        {
            float o = RockAmbientOcclusion.Openness(Vector3.zero, Vector3.up, 2f, 24, (p, d, m) => false);
            Assert.AreEqual(1f, o, 1e-6f);
        }

        [Test]
        public void Openness_FloorOfANarrowSlot_IsMostlyClosed()
        {
            // Walls at x = +-0.2 m, 2 m tall: a crack in the stone.
            bool Slot(Vector3 p, Vector3 d, float max)
            {
                if (Mathf.Abs(d.x) < 1e-5f) return false;
                float t = ((d.x > 0 ? 0.2f : -0.2f) - p.x) / d.x;
                return t > 0f && t <= max && p.y + d.y * t < 2f;
            }
            float o = RockAmbientOcclusion.Openness(Vector3.zero, Vector3.up, 2f, 24, Slot);
            Assert.That(o, Is.LessThan(0.45f));
            Assert.That(o, Is.GreaterThan(0f), "the open top of the crack still sees sky");
        }

        [Test]
        public void Openness_FollowsTheNormal()
        {
            // Anything below y = 0 blocks: a downward normal sees only the blocker.
            float o = RockAmbientOcclusion.Openness(Vector3.zero, Vector3.down, 2f, 24, (p, d, m) => d.y < 0f);
            Assert.AreEqual(0f, o, 1e-6f);
        }

        [Test]
        public void Encode_KeepsFacesBrightAndJointsDark()
        {
            Assert.AreEqual(255, RockAmbientOcclusion.Encode(1f));
            Assert.That(RockAmbientOcclusion.Encode(0f), Is.InRange(40, 52));
            Assert.That(RockAmbientOcclusion.Encode(0.5f), Is.GreaterThan(RockAmbientOcclusion.Encode(0.2f)));
        }

        [Test]
        public void HemisphereDirection_IsCosineWeightedAndDeterministic()
        {
            // A cosine-weighted hemisphere has mean height 2/3.
            const int n = 512;
            float sum = 0f;
            for (int i = 0; i < n; i++) sum += RockAmbientOcclusion.HemisphereDirection(i, n).y;
            Assert.AreEqual(2f / 3f, sum / n, .01f);
            Assert.AreEqual(RockAmbientOcclusion.HemisphereDirection(5, 24), RockAmbientOcclusion.HemisphereDirection(5, 24));
        }

        [Test]
        public void Openness_NoSamples_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                RockAmbientOcclusion.Openness(Vector3.zero, Vector3.up, 1f, 0, (p, d, m) => false));
        }

        [Test]
        public void Openness_ZeroNormal_FallsBackToUp()
        {
            float o = RockAmbientOcclusion.Openness(Vector3.zero, Vector3.zero, 2f, 24, (p, d, m) => d.y < 0f);
            Assert.AreEqual(1f, o, 1e-6f);
        }
    }
}
