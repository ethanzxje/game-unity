using MyVrGame.Core.Comfort;
using MyVrGame.Core.Settings;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    /// <summary>07-comfort.md "Vignette on foot": strength ∝ speed share; Low clear ≤ 40° / dark ≥ 55°, High 28° / 42°.</summary>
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
        public void Angles_Low_40To55()
        {
            VignetteMath.Angles(VignetteLevel.Low, out float clear, out float dark);
            Assert.AreEqual(40f, clear, Tol);
            Assert.AreEqual(55f, dark, Tol);
        }

        [Test]
        public void Angles_High_28To42()
        {
            VignetteMath.Angles(VignetteLevel.High, out float clear, out float dark);
            Assert.AreEqual(28f, clear, Tol);
            Assert.AreEqual(42f, dark, Tol);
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
