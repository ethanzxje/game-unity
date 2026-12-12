using MyVrGame.Core.Settings;
using NUnit.Framework;

namespace MyVrGame.UI.Tests
{
    // Requirements: docs/game/06-ui-ux.md Settings page; 07-comfort.md Settings (vignette Off / Low / High).
    public class SettingsEditsTests
    {
        [Test]
        public void SetVolume_ClampsToRange()
        {
            var s = GameSettings.CreateDefault();
            SettingsEdits.SetVolume(MenuControlId.EffectsVolume, s, 1.7f, 0.05f);
            Assert.AreEqual(1f, s.effectsVolume, 1e-5f);
            SettingsEdits.SetVolume(MenuControlId.EffectsVolume, s, -2f, 0.05f);
            Assert.AreEqual(0f, s.effectsVolume, 1e-5f);
        }

        [Test]
        public void SetVolume_NaN_BecomesZero()
        {
            var s = GameSettings.CreateDefault();
            SettingsEdits.SetVolume(MenuControlId.VoiceVolume, s, float.NaN, 0.05f);
            Assert.AreEqual(0f, s.voiceVolume, 1e-5f);
        }

        [Test]
        public void VignetteNext_StopsAtHigh()
        {
            var s = GameSettings.CreateDefault();
            s.onFootVignette = VignetteLevel.High;
            Assert.IsFalse(SettingsEdits.Apply(MenuControlId.VignetteNext, s));
            Assert.AreEqual(VignetteLevel.High, s.onFootVignette);
        }

        [Test]
        public void VignettePrevious_FromLow_IsOff()
        {
            var s = GameSettings.CreateDefault();
            Assert.AreEqual(VignetteLevel.Low, s.onFootVignette, "07-comfort.md: walking vignette Low by default");
            Assert.IsTrue(SettingsEdits.Apply(MenuControlId.VignettePrevious, s));
            Assert.AreEqual(VignetteLevel.Off, s.onFootVignette);
            Assert.IsFalse(SettingsEdits.Apply(MenuControlId.VignettePrevious, s));
        }

        [Test]
        public void WalkDirection_DefaultLook_PressLookAtStartSelectsIt()
        {
            // 07-comfort.md Settings: Walk direction Look (default) / Look at start.
            var s = GameSettings.CreateDefault();
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.WalkDirectionLook, s));
            Assert.IsTrue(SettingsEdits.Apply(MenuControlId.WalkDirectionLookAtStart, s));
            Assert.AreEqual(WalkDirection.LookAtStart, s.walkDirection);
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.WalkDirectionLookAtStart, s));
            Assert.IsFalse(SettingsEdits.IsSelected(MenuControlId.WalkDirectionLook, s));
            Assert.IsFalse(SettingsEdits.Apply(MenuControlId.WalkDirectionLookAtStart, s), "no change the second time");
        }

        [Test]
        public void BoatMotionSubtle_IsSelectedAfterPress()
        {
            var s = GameSettings.CreateDefault();
            SettingsEdits.Apply(MenuControlId.BoatMotionSubtle, s);
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.BoatMotionSubtle, s));
            Assert.IsFalse(SettingsEdits.IsSelected(MenuControlId.BoatMotionNone, s));
        }

        [Test]
        public void Defaults_ShowEasyAndNoBoatMotion()
        {
            var s = GameSettings.CreateDefault();
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.RowingEasy, s));
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.BoatMotionNone, s));
        }
    }
}
