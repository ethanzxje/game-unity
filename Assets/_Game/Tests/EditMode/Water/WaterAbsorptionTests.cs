using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water: Color / Clarity" (rebuild 2026-12-12, brighter palette by user request 2026-12-12):
    // per-channel Beer-Lambert with k ~ (1.5, 0.6, 0.95) 1/m; shallow #71BCAC at the reference depth, deep #266B6D
    // beyond ~3 m; the bed shows in the first ~1-2 m only.
    public sealed class WaterAbsorptionTests
    {
        private static readonly Vector3 K = new Vector3(1.5f, 0.6f, 0.95f);
        private const float RefDepth = 0.3f;
        private const float RefNdv = 0.5f;

        private static Vector3 Lin(byte r, byte g, byte b)
        {
            Color c = new Color32(r, g, b, 255);
            Color l = c.linear;
            return new Vector3(l.r, l.g, l.b);
        }

        private static readonly Vector3 Deep = Lin(0x26, 0x6B, 0x6D);
        private static readonly Vector3 Shallow = Lin(0x71, 0xBC, 0xAC);

        [Test]
        public void PathLength_IsLongerAtGrazingViews()
        {
            Assert.AreEqual(2f, WaterAbsorption.PathLength(1f, 1f), 1e-4f, "straight down: down + up");
            Assert.Greater(WaterAbsorption.PathLength(1f, 0.2f), WaterAbsorption.PathLength(1f, 0.8f));
            // Refraction caps the underwater angle at ~48.6 deg, so even a grazing view travels < 1.52 x depth.
            Assert.Less(WaterAbsorption.PathLength(1f, 0f), 1f + 1.52f);
        }

        [Test]
        public void BodyColor_ReproducesThePalette()
        {
            Vector3 bed = WaterAbsorption.BedColorForShallow(K, Deep, Shallow, RefDepth, RefNdv);
            Vector3 shallow = WaterAbsorption.BodyColor(K, Deep, bed, RefDepth, RefNdv);
            Assert.AreEqual(Shallow.x, shallow.x, 0.01f);
            Assert.AreEqual(Shallow.y, shallow.y, 0.01f);
            Assert.AreEqual(Shallow.z, shallow.z, 0.01f);
            Vector3 deep = WaterAbsorption.BodyColor(K, Deep, bed, 4f, RefNdv);
            Assert.AreEqual(Deep.x, deep.x, 0.01f);
            Assert.AreEqual(Deep.y, deep.y, 0.01f);
            Assert.AreEqual(Deep.z, deep.z, 0.01f);
        }

        [Test]
        public void BodyColor_StaysJade_AtEveryDepth()
        {
            Vector3 bed = WaterAbsorption.BedColorForShallow(K, Deep, Shallow, RefDepth, RefNdv);
            for (float d = 0.1f; d <= 4f; d += 0.3f)
            {
                Vector3 c = WaterAbsorption.BodyColor(K, Deep, bed, d, RefNdv);
                Assert.Greater(c.y, c.x, "green > red at " + d + " m");
                Assert.Greater(c.y, c.z * 0.9f, "green-led teal at " + d + " m");
            }
        }

        [Test]
        public void BedVisibility_OnlyInTheFirstMetres()
        {
            Assert.Greater(WaterAbsorption.BedVisibility(K, 0.5f, RefNdv), 0.3f, "0.5 m: bed clearly visible");
            Assert.Less(WaterAbsorption.BedVisibility(K, 2f, RefNdv), 0.1f, "2 m: bed nearly gone");
            Assert.Less(WaterAbsorption.BedVisibility(K, 4f, RefNdv), 0.01f, "4 m: not see-through");
        }
    }
}
