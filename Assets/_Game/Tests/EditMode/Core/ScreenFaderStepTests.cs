using MyVrGame.Core.Flow;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    public sealed class ScreenFaderStepTests
    {
        [Test]
        public void HitchFrame_CannotSkipThe02sFade()
        {
            // A 0.5 s hitch (resume after focus loss) must not finish a 0.2 s fade in one frame.
            Assert.AreEqual(ScreenFader.MaxFadeStep, ScreenFader.FadeStep(0.5f), 1e-6f);
            Assert.Less(ScreenFader.FadeStep(0.5f), 0.2f);
            Assert.GreaterOrEqual(0.2f / ScreenFader.MaxFadeStep, 5f, "a 0.2 s fade spans at least 5 frames");
        }

        [Test]
        public void NormalFrame_PassesThrough_NegativeIsZero()
        {
            Assert.AreEqual(1f / 72f, ScreenFader.FadeStep(1f / 72f), 1e-6f);
            Assert.AreEqual(0f, ScreenFader.FadeStep(-1f), 1e-6f);
        }
    }
}
