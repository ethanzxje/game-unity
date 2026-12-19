using MyVrGame.Core.Settings;
using NUnit.Framework;

namespace MyVrGame.UI.Tests
{
    // Goal 2026-12-13 B6: a minimal start screen (Start / Settings / Quit) and a Graphics page for the quality tier
    // (09-performance.md "Quality tiers": Auto / Low / Medium / High, High hidden on Quest 3S).
    public class StartScreenMenuTests
    {
        private MenuModel model;
        private GameSettings settings;

        [SetUp]
        public void SetUp()
        {
            model = new MenuModel();
            settings = GameSettings.CreateDefault();
        }

        [Test]
        public void OpenStartScreen_ShowsStartSettingsGraphicsQuit_NoGameRows()
        {
            model.OpenStartScreen();
            Assert.IsTrue(model.IsStartScreen);
            Assert.IsTrue(model.IsAvailable(MenuControlId.Start));
            Assert.IsTrue(model.IsAvailable(MenuControlId.Settings));
            Assert.IsTrue(model.IsAvailable(MenuControlId.Graphics));
            Assert.IsTrue(model.IsAvailable(MenuControlId.Quit));
            Assert.IsFalse(model.IsAvailable(MenuControlId.Continue));
            Assert.IsFalse(model.IsAvailable(MenuControlId.NewJourney));
            Assert.IsFalse(model.IsAvailable(MenuControlId.RestartCheckpoint));
            Assert.IsFalse(model.IsAvailable(MenuControlId.Controls));
        }

        [Test]
        public void PauseMenu_HasNoStartRow()
        {
            model.Open();
            Assert.IsFalse(model.IsAvailable(MenuControlId.Start));
            Assert.IsTrue(model.IsAvailable(MenuControlId.Continue));
            Assert.IsTrue(model.IsAvailable(MenuControlId.Graphics));
        }

        [Test]
        public void Press_Start_StartsTheGame()
        {
            model.OpenStartScreen();
            Assert.AreEqual(MenuAction.StartGame, model.Press(MenuControlId.Start, settings));
        }

        [Test]
        public void Back_OnStartScreen_StaysOpen()
        {
            model.OpenStartScreen();
            Assert.AreEqual(MenuAction.None, model.Back());
            Assert.IsTrue(model.IsOpen);
        }

        [Test]
        public void Quit_OnStartScreen_AsksThenQuits()
        {
            model.OpenStartScreen();
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.Quit, settings));
            Assert.AreEqual(MenuConfirm.Quit, model.Confirm);
            Assert.AreEqual(MenuAction.Quit, model.Press(MenuControlId.ConfirmYes, settings));
        }

        [Test]
        public void Graphics_AllThreeTierButtonsFitInsidePanel()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
                MyVrGame.EditorTools.Builders.MenuBuilder.MenuPrefabPath);
            var panel = (UnityEngine.RectTransform)prefab.transform.Find("Panel");
            int count = 0;
            foreach (var control in panel.GetComponentsInChildren<MenuControl>(true))
            {
                if (!MenuModel.IsQuality(control.Id)) continue;
                var rect = (UnityEngine.RectTransform)control.transform;
                Assert.Less(rect.anchoredPosition.x + rect.rect.xMax, panel.rect.xMax, control.name);
                count++;
            }
            Assert.AreEqual(3, count);
        }

        [Test]
        public void Graphics_PressTier_ChangesQualityTier()
        {
            model.OpenStartScreen();
            model.Press(MenuControlId.Graphics, settings);
            Assert.AreEqual(MenuPage.Graphics, model.Page);
            Assert.IsFalse(model.IsAvailable(MenuControlId.MasterVolume), "settings controls hidden on the Graphics page");
            Assert.AreEqual(MenuAction.SettingsChanged, model.Press(MenuControlId.QualityLow, settings));
            Assert.AreEqual(QualityTier.Low, settings.qualityTier);
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.QualityLow, settings));
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.QualityLow, settings), "same tier again: no change");
        }

        [Test]
        public void Graphics_AutoShowsMediumSelected()
        {
            settings.qualityTier = QualityTier.Auto;
            Assert.IsTrue(SettingsEdits.IsSelected(MenuControlId.QualityMedium, settings));
            Assert.IsFalse(SettingsEdits.IsSelected(MenuControlId.QualityHigh, settings));
        }

        [Test]
        public void Graphics_HighHiddenWhenNotAllowed()
        {
            model.Open();
            model.HighTierAllowed = false;
            model.Press(MenuControlId.Graphics, settings);
            Assert.IsFalse(model.IsAvailable(MenuControlId.QualityHigh));
            Assert.IsTrue(model.IsAvailable(MenuControlId.QualityMedium));
        }

        [Test]
        public void QualityTierValues_FollowTheTierTable()
        {
            Assert.AreEqual(OVRManager.FoveatedRenderingLevel.High, QualityTierValues.Foveation(QualityTier.Low));
            Assert.AreEqual(OVRManager.FoveatedRenderingLevel.Medium, QualityTierValues.Foveation(QualityTier.Auto));
            Assert.AreEqual(OVRManager.FoveatedRenderingLevel.Medium, QualityTierValues.Foveation(QualityTier.Medium));
            Assert.AreEqual(OVRManager.FoveatedRenderingLevel.Low, QualityTierValues.Foveation(QualityTier.High));
            Assert.AreEqual(0.8f, QualityTierValues.RenderScale(QualityTier.Low), 1e-6f);
            Assert.AreEqual(1f, QualityTierValues.RenderScale(QualityTier.Medium), 1e-6f);
            Assert.AreEqual(1f, QualityTierValues.RenderScale(QualityTier.Auto), 1e-6f);
            Assert.AreEqual(0.7f, QualityTierValues.LodBias(QualityTier.Low), 1e-6f);
            Assert.AreEqual(1f, QualityTierValues.LodBias(QualityTier.Medium), 1e-6f);
            Assert.AreEqual(1.5f, QualityTierValues.LodBias(QualityTier.High), 1e-6f);
        }

        [Test]
        public void UnwiredVolumeSliders_HiddenAndUnavailable_MasterStays()
        {
            // Review 2026-12-14: music / effects / voice sliders wrote settings nothing read.
            model.Open();
            model.Press(MenuControlId.Settings, settings);
            Assert.IsTrue(model.IsAvailable(MenuControlId.MasterVolume));
            Assert.IsFalse(model.IsVisible(MenuControlId.MusicVolume));
            Assert.IsFalse(model.IsAvailable(MenuControlId.MusicVolume));
            Assert.IsFalse(model.IsAvailable(MenuControlId.EffectsVolume));
            Assert.IsFalse(model.IsAvailable(MenuControlId.VoiceVolume));
        }
    }
}
