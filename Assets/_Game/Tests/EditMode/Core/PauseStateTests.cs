using MyVrGame.Core.Pause;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    // 07-comfort.md: the player can always pause; pause on focus loss (store rule, 08-architecture.md Core module).
    public sealed class PauseStateTests
    {
        [Test]
        public void Set_FirstReason_PausesAndReportsChange()
        {
            var s = new PauseState();
            Assert.IsTrue(s.Set(PauseReason.FocusLost, true));
            Assert.IsTrue(s.IsPaused);
        }

        [Test]
        public void Clear_OneOfTwoReasons_StaysPaused()
        {
            var s = new PauseState();
            s.Set(PauseReason.FocusLost, true);
            s.Set(PauseReason.Menu, true);
            Assert.IsFalse(s.Set(PauseReason.FocusLost, false));
            Assert.IsTrue(s.IsPaused);
        }

        [Test]
        public void Clear_LastReason_ResumesAndReportsChange()
        {
            var s = new PauseState();
            s.Set(PauseReason.Menu, true);
            Assert.IsTrue(s.Set(PauseReason.Menu, false));
            Assert.IsFalse(s.IsPaused);
        }

        [Test]
        public void Set_SameReasonTwice_ReportsNoSecondChange()
        {
            var s = new PauseState();
            s.Set(PauseReason.AppPaused, true);
            Assert.IsFalse(s.Set(PauseReason.AppPaused, true));
        }
    }
}
