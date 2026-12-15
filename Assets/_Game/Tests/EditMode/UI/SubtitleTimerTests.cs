using NUnit.Framework;

namespace MyVrGame.UI.Tests
{
    /// <summary>06-ui-ux.md "Subtitles": shown for the clip + 0.6 s, at least 1.5 s, off when the setting is off.</summary>
    public sealed class SubtitleTimerTests
    {
        [Test]
        public void Show_Disabled_NothingShown()
        {
            var t = new SubtitleTimer();
            Assert.IsFalse(t.Show("Hello", 3f, false));
            Assert.IsFalse(t.Visible);
        }

        [Test]
        public void Show_EmptyText_NothingShown()
        {
            var t = new SubtitleTimer();
            Assert.IsFalse(t.Show("", 3f, true));
            Assert.IsFalse(t.Visible);
        }

        [Test]
        public void Tick_LongLine_HiddenAfterClipPlusLinger()
        {
            var t = new SubtitleTimer();
            Assert.IsTrue(t.Show("Line", 3f, true));
            Assert.IsFalse(t.Tick(3.5f));
            Assert.IsTrue(t.Visible);
            Assert.IsTrue(t.Tick(0.11f), "gone after 3 + 0.6 s");
            Assert.IsFalse(t.Visible);
        }

        [Test]
        public void Tick_ShortLine_AtLeastMinSeconds()
        {
            var t = new SubtitleTimer();
            t.Show("Hi", 0.2f, true);
            Assert.IsFalse(t.Tick(1.4f));
            Assert.IsTrue(t.Tick(0.11f), "1.5 s minimum");
        }

        [Test]
        public void Show_NewLine_ReplacesOld()
        {
            var t = new SubtitleTimer();
            t.Show("One", 5f, true);
            t.Tick(4f);
            t.Show("Two", 0.5f, true);
            Assert.IsFalse(t.Tick(1.4f));
            Assert.IsTrue(t.Tick(0.2f));
        }

        [Test]
        public void Hide_ClearsAtOnce()
        {
            var t = new SubtitleTimer();
            t.Show("One", 5f, true);
            t.Hide();
            Assert.IsFalse(t.Visible);
            Assert.IsFalse(t.Tick(0.1f));
        }
    }
}
