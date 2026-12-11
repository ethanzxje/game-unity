using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    // Sun conventions: azimuth 0 = +Z, 90 = +X; the light shines away from the sun.
    public sealed class SunMathTests
    {
        [Test]
        public void TowardSun_AtZenith_PointsUp()
        {
            Vector3 d = SunMath.TowardSun(90f, 123f);
            Assert.AreEqual(1f, d.y, 1e-5f);
        }

        [Test]
        public void TowardSun_East_OnTheHorizon_IsPlusX()
        {
            Vector3 d = SunMath.TowardSun(0f, 90f);
            Assert.AreEqual(1f, d.x, 1e-5f);
            Assert.AreEqual(0f, d.y, 1e-5f);
            Assert.AreEqual(0f, d.z, 1e-5f);
        }

        [Test]
        public void LightRotation_ForwardIsAwayFromTheSun()
        {
            foreach (Vector2 ea in new[] { new Vector2(6f, 90f), new Vector2(38f, 120f), new Vector2(20f, 270f), new Vector2(32f, 200f) })
            {
                Vector3 forward = SunMath.LightRotation(ea.x, ea.y) * Vector3.forward;
                Vector3 toward = SunMath.TowardSun(ea.x, ea.y);
                Assert.AreEqual(-1f, Vector3.Dot(forward, toward), 1e-4f, ea.ToString());
            }
        }

        [Test]
        public void LightRotation_AfternoonPreset_IsTheRowingPoolSun()
        {
            // RowingPoolLayout.SunEuler (20, 90, 0): the V4 low-sun view faces this sun.
            Quaternion q = SunMath.LightRotation(20f, 270f);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(20f, 90f, 0f), q), 0.01f);
        }

        [Test]
        public void DiskCosines_InnerIsInsideOuter_AndMatchTheDiameter()
        {
            Vector2 c = SunMath.DiskCosines(1.2f);
            Assert.Greater(c.x, c.y);
            float mid = Mathf.Acos((c.x + c.y) * 0.5f) * Mathf.Rad2Deg;
            // The cosine average sits ~4 % outside the radius (small-angle: r * sqrt((0.7² + 1.3²) / 2)).
            Assert.AreEqual(0.6f, mid, 0.04f, "half-brightness edge at the radius");
        }
    }
}
