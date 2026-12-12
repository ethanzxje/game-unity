using MyVrGame.Core.Comfort;
using MyVrGame.Core.Settings;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    /// <summary>07-comfort.md "Vignette on foot": strength ∝ motion share; Low clear ≤ 30° / dark ≥ 45°, High 22° / 36°.</summary>
    public sealed class VignetteMathTests
    {
        private const float Tol = 1e-4f;

        [Test]
        public void Strength_Off_AlwaysZero()
        {
            Assert.AreEqual(0f, VignetteMath.Strength(1f, VignetteLevel.Off), Tol);
        }

        [Test]
        public void Strength_AtRest_Zero()
        {
            Assert.AreEqual(0f, VignetteMath.Strength(0f, VignetteLevel.Low), Tol);
        }

        [Test]
        public void Strength_FullSpeed_One()
        {
            Assert.AreEqual(1f, VignetteMath.Strength(1f, VignetteLevel.Low), Tol);
            Assert.AreEqual(1f, VignetteMath.Strength(1f, VignetteLevel.High), Tol);
        }

        [Test]
        public void Strength_HalfSpeed_Half()
        {
            Assert.AreEqual(0.5f, VignetteMath.Strength(0.5f, VignetteLevel.Low), Tol);
        }

        [Test]
        public void Strength_OutOfRangeOrNaN_Clamped()
        {
            Assert.AreEqual(1f, VignetteMath.Strength(3f, VignetteLevel.Low), Tol);
            Assert.AreEqual(0f, VignetteMath.Strength(-1f, VignetteLevel.Low), Tol);
            Assert.AreEqual(0f, VignetteMath.Strength(float.NaN, VignetteLevel.Low), Tol);
        }

        [Test]
        public void Angles_Low_30To45()
        {
            VignetteMath.Angles(VignetteLevel.Low, out float clear, out float dark);
            Assert.AreEqual(30f, clear, Tol);
            Assert.AreEqual(45f, dark, Tol);
        }

        [Test]
        public void Angles_Low_FullyDarkInsideQuest3View()
        {
            // Quest 3 per-eye half-angles are ≈ 45–55°: the dark edge must sit at or inside 45° to be seen at all.
            VignetteMath.Angles(VignetteLevel.Low, out _, out float dark);
            Assert.LessOrEqual(dark, 45f);
        }

        [Test]
        public void Angles_High_22To36()
        {
            VignetteMath.Angles(VignetteLevel.High, out float clear, out float dark);
            Assert.AreEqual(22f, clear, Tol);
            Assert.AreEqual(36f, dark, Tol);
        }

        [Test]
        public void Angles_HighNarrowerThanLow()
        {
            VignetteMath.Angles(VignetteLevel.Low, out float lowClear, out _);
            VignetteMath.Angles(VignetteLevel.High, out float highClear, out _);
            Assert.Less(highClear, lowClear);
        }
    }
}
