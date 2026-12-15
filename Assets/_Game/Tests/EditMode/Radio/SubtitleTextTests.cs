using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>06-ui-ux.md "Subtitles": English text (the recorded language) of the variant played, Vietnamese if no English.</summary>
    public sealed class SubtitleTextTests
    {
        [Test]
        public void SubtitleText_PrefersEnglishVariant()
        {
            var e = new RadioLineEntry { text = new[] { "vi 1", "vi 2" }, textEn = new[] { "en 1", "en 2" } };
            Assert.AreEqual("en 2", FatherRadio.SubtitleText(e, 1));
        }

        [Test]
        public void SubtitleText_NoEnglish_FallsBackToText()
        {
            var e = new RadioLineEntry { text = new[] { "vi 1" }, textEn = new string[0] };
            Assert.AreEqual("vi 1", FatherRadio.SubtitleText(e, 0));
        }

        [Test]
        public void SubtitleText_VariantOutOfRange_FirstOrEmpty()
        {
            var e = new RadioLineEntry { text = new[] { "vi 1" }, textEn = new[] { "en 1" } };
            Assert.AreEqual("en 1", FatherRadio.SubtitleText(e, 5));
            Assert.AreEqual("", FatherRadio.SubtitleText(new RadioLineEntry(), 0));
        }
    }
}
