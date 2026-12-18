using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    /// <summary>04-art-direction.md "Sea1 Showcase", Sky row: painted cloud layers at different scales, no geometric
    /// edge at the horizon, low high-frequency detail.</summary>
    public class Sea1CloudLayersTests
    {
        private const int W = 256, H = 128;

        [Test]
        public void LatLongDirection_CentreIsMinusZ_ThreeQuartersIsPlusX()
        {
            // Measured: Unity's cube-from-lat-long import puts u = 0.75 on +X and the centre on -Z.
            Vector3 centre = Sea1CloudLayers.LatLongDirection(W / 2, H / 2, W, H);
            Vector3 quarter = Sea1CloudLayers.LatLongDirection(W * 3 / 4, H / 2, W, H);
            Assert.That(Vector3.Dot(centre, Vector3.back), Is.GreaterThan(0.99f));
            Assert.That(Vector3.Dot(quarter, Vector3.right), Is.GreaterThan(0.99f));
        }

        [Test]
        public void Density_StaysInRange_AndIsZeroBelowTheHorizon()
        {
            for (int y = 0; y < H; y += 3)
            for (int x = 0; x < W; x += 3)
            {
                Vector3 d = Sea1CloudLayers.LatLongDirection(x, y, W, H);
                float v = Sea1CloudLayers.Density(d);
                Assert.That(v, Is.InRange(0f, 1f));
                if (d.y <= 0f) Assert.AreEqual(0f, v);
            }
        }

        [Test]
        public void Density_LowBeltIsBusierThanTheZenith_AndTheSkyStaysMostlyOpen()
        {
            float belt = Cover(8f, 20f), zenith = Cover(75f, 90f), all = Cover(0.5f, 90f);
            Assert.That(belt, Is.GreaterThan(zenith * 2f));
            Assert.That(all, Is.InRange(0.08f, 0.45f), "share of the dome with visible cloud");
        }

        [Test]
        public void Density_HasNoSeamAcrossTheLatLongWrap()
        {
            // Columns 0 and W-1 are neighbours on the sphere: their step must look like any other step in the row.
            for (int y = 10; y < H / 2; y += 4)
            {
                float maxStep = 0f;
                for (int x = 1; x < W; x++)
                    maxStep = Mathf.Max(maxStep, Mathf.Abs(Sea1CloudLayers.Density(Sea1CloudLayers.LatLongDirection(x, y, W, H)) -
                                                           Sea1CloudLayers.Density(Sea1CloudLayers.LatLongDirection(x - 1, y, W, H))));
                float wrap = Mathf.Abs(Sea1CloudLayers.Density(Sea1CloudLayers.LatLongDirection(0, y, W, H)) -
                                       Sea1CloudLayers.Density(Sea1CloudLayers.LatLongDirection(W - 1, y, W, H)));
                Assert.That(wrap, Is.LessThanOrEqualTo(maxStep + 1e-4f), $"row {y}");
            }
        }

        [Test]
        public void Shade_IsLighterOnTheSunSideOfAPuff()
        {
            Vector3 sun = new Vector3(0.37f, 0.22f, 0.90f).normalized;
            float sunward = 0f, away = 0f;
            int n = 0;
            for (int y = 0; y < H / 2; y++)
            for (int x = 0; x < W; x++)
            {
                Vector3 d = Sea1CloudLayers.LatLongDirection(x, y, W, H);
                if (Sea1CloudLayers.Density(d) < 0.3f) continue;
                float s = Sea1CloudLayers.Shade(d, sun);
                Assert.That(s, Is.InRange(0f, 1f));
                Vector3 toSun = (sun - Vector3.Dot(sun, d) * d).normalized;
                float edge = Sea1CloudLayers.Density((d + toSun * 0.03f).normalized) - Sea1CloudLayers.Density((d - toSun * 0.03f).normalized);
                if (edge < -0.1f) { sunward += s; n++; }
                else if (edge > 0.1f) away += s;
            }
            Assert.That(n, Is.GreaterThan(20));
            Assert.That(sunward / n, Is.GreaterThan(0.5f));
        }

        [Test]
        public void Density_IsSmoothAtOnePixelOfA1024Face()
        {
            // One pixel of a 1024² face is ~0.088 deg; a neighbour must not jump (no sparkle in the headset).
            float step = Mathf.PI / 2f / 1024f;
            for (int i = 0; i < 400; i++)
            {
                float az = i * 0.0157f, el = 0.05f + (i % 40) * 0.03f;
                var d = new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az));
                var e = new Vector3(Mathf.Cos(el) * Mathf.Sin(az + step), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az + step));
                Assert.AreEqual(Sea1CloudLayers.Density(d), Sea1CloudLayers.Density(e), 0.08f);
            }
        }

        [Test]
        public void EncodeDensity_ClearSkyStaysBelowTheSea1Threshold_CoresReachFull()
        {
            const float threshold = 1f - Sea1CloudLayers.DesignCoverage; // Sea1 preset _CloudCoverage
            Assert.AreEqual(0f, Sea1CloudLayers.EncodeDensity(0f));
            Assert.That(Sea1CloudLayers.EncodeDensity(0.04f), Is.LessThan(threshold));
            Assert.That(Sea1CloudLayers.EncodeDensity(0.3f), Is.GreaterThan(threshold + 0.1f));
            Assert.AreEqual(1f, Sea1CloudLayers.EncodeDensity(1f), 1e-6f);
        }

        private static float Cover(float minElev, float maxElev)
        {
            int hit = 0, all = 0;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Vector3 d = Sea1CloudLayers.LatLongDirection(x, y, W, H);
                float elev = Mathf.Asin(d.y) * Mathf.Rad2Deg;
                if (elev < minElev || elev > maxElev) continue;
                all++;
                if (Sea1CloudLayers.Density(d) > 0.4f) hit++;
            }
            return all == 0 ? 0f : (float)hit / all;
        }
    }
}
