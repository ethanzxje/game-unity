using MyVrGame.Core.Flow;
using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>02-gameplay.md §9: the radio works from scene 2; after credits → start a new run hears it again.</summary>
    public sealed class RadioActivityTests
    {
        [Test]
        public void IsActive_FromIntoBoat_NotInMemoryTitleOrStart()
        {
            Assert.IsFalse(RadioActivity.IsActive(ChapterState.Intro, false));
            Assert.IsFalse(RadioActivity.IsActive(ChapterState.StartScreen, false));
            Assert.IsTrue(RadioActivity.IsActive(ChapterState.IntoBoat, false));
            Assert.IsTrue(RadioActivity.IsActive(ChapterState.Puzzle, false));
            Assert.IsFalse(RadioActivity.IsActive(ChapterState.Memory, false));
            Assert.IsFalse(RadioActivity.IsActive(ChapterState.Title, false));
        }

        [Test]
        public void IsActive_AfterEndingFade_Off()
        {
            Assert.IsFalse(RadioActivity.IsActive(ChapterState.Ending, true));
        }

        [Test]
        public void StartsNewRun_StartScreenAndIntro_ClearTheFade()
        {
            Assert.IsTrue(RadioActivity.StartsNewRun(ChapterState.StartScreen));
            Assert.IsTrue(RadioActivity.StartsNewRun(ChapterState.Intro));
            Assert.IsFalse(RadioActivity.StartsNewRun(ChapterState.Ending));
            // Ending fade → credits → start: once the fade is cleared, the boat scene has the radio again.
            Assert.IsTrue(RadioActivity.IsActive(ChapterState.IntoBoat, false));
        }
    }
}
