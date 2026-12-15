using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>docs/game/radio/README.md "Modes": Wit + Claude when configured, offline fallback otherwise, mode logged.</summary>
    public sealed class RadioAiModeTests
    {
        [Test]
        public void Resolve_NoWit_Offline_EvenWithKey()
        {
            Assert.AreEqual(RadioAiMode.Offline, RadioAiModes.Resolve(false, true));
            Assert.AreEqual(RadioAiMode.Offline, RadioAiModes.Resolve(false, false));
        }

        [Test]
        public void Resolve_WitNoKey_Wit()
        {
            Assert.AreEqual(RadioAiMode.Wit, RadioAiModes.Resolve(true, false));
        }

        [Test]
        public void Resolve_WitAndKey_WitAndClaude()
        {
            Assert.AreEqual(RadioAiMode.WitAndClaude, RadioAiModes.Resolve(true, true));
        }

        [Test]
        public void LogLine_NamesEachMode()
        {
            StringAssert.Contains("AI mode: Offline", RadioAiModes.LogLine(RadioAiMode.Offline));
            StringAssert.Contains("AI mode: Wit ", RadioAiModes.LogLine(RadioAiMode.Wit));
            StringAssert.Contains("AI mode: WitAndClaude", RadioAiModes.LogLine(RadioAiMode.WitAndClaude));
        }
    }
}
