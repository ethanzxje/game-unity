using MyVrGame.Core.Settings;
using NUnit.Framework;

namespace MyVrGame.UI.Tests
{
    // Requirements: docs/game/06-ui-ux.md "Screens and panels" (pause menu, Settings / Controls pages, confirm).
    public class MenuModelTests
    {
        private MenuModel model;
        private GameSettings settings;

        [SetUp]
        public void SetUp()
        {
            model = new MenuModel();
            settings = GameSettings.CreateDefault();
            model.Open();
        }

        [Test]
        public void Open_StartsOnSettingsWithoutQuestion()
        {
            Assert.IsTrue(model.IsOpen);
            Assert.AreEqual(MenuPage.Settings, model.Page);
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
        }

        [Test]
        public void Press_Continue_Resumes()
        {
            Assert.AreEqual(MenuAction.Resume, model.Press(MenuControlId.Continue, settings));
        }

        [Test]
        public void Back_WithoutQuestion_Resumes()
        {
            Assert.AreEqual(MenuAction.Resume, model.Back());
        }

        [Test]
        public void Back_WithQuestion_CancelsQuestionOnly()
        {
            model.Press(MenuControlId.Quit, settings);
            Assert.AreEqual(MenuAction.None, model.Back());
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
            Assert.IsTrue(model.IsOpen);
        }

        [Test]
        public void Press_NewJourney_AsksBeforeActing()
        {
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.NewJourney, settings));
            Assert.AreEqual(MenuConfirm.NewJourney, model.Confirm);
            Assert.AreEqual(MenuAction.NewJourney, model.Press(MenuControlId.ConfirmYes, settings));
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
        }

        [Test]
        public void RestartCheckpoint_CanCancelAndMustConfirm()
        {
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.RestartCheckpoint, settings));
            Assert.AreEqual(MenuConfirm.RestartCheckpoint, model.Confirm);
            Assert.AreEqual(MenuAction.None, model.Back());
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
            model.Press(MenuControlId.RestartCheckpoint, settings);
            Assert.AreEqual(MenuAction.RestartCheckpoint, model.Press(MenuControlId.ConfirmYes, settings));
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
        }

        [Test]
        public void Press_QuitThenYes_Quits()
        {
            model.Press(MenuControlId.Quit, settings);
            Assert.AreEqual(MenuAction.Quit, model.Press(MenuControlId.ConfirmYes, settings));
        }

        [Test]
        public void Press_QuitThenNo_StaysOpen()
        {
            model.Press(MenuControlId.Quit, settings);
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.ConfirmNo, settings));
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
        }

        [Test]
        public void Press_ConfirmYesWithoutQuestion_DoesNothing()
        {
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.ConfirmYes, settings));
        }

        [Test]
        public void Press_Controls_SwitchesPage_AndHidesSettingsControls()
        {
            model.Press(MenuControlId.Controls, settings);
            Assert.AreEqual(MenuPage.Controls, model.Page);
            Assert.IsFalse(model.IsAvailable(MenuControlId.RowingRealistic));
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.RowingRealistic, settings));
            Assert.AreEqual(RowingStyle.Easy, settings.rowing);
        }

        [Test]
        public void Press_SettingsControlWhileAsking_IsIgnored()
        {
            model.Press(MenuControlId.NewJourney, settings);
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.BoatMotionSubtle, settings));
            Assert.AreEqual(BoatMotionLevel.None, settings.boatMotion);
        }

        [Test]
        public void Press_NavigationWhileAsking_CancelsQuestion()
        {
            model.Press(MenuControlId.NewJourney, settings);
            model.Press(MenuControlId.Controls, settings);
            Assert.AreEqual(MenuConfirm.None, model.Confirm);
        }

        [Test]
        public void Press_Calibrate_Recenters()
        {
            Assert.AreEqual(MenuAction.Recenter, model.Press(MenuControlId.Calibrate, settings));
        }

        [Test]
        public void Press_RowingRealistic_ChangesSettingOnce()
        {
            Assert.AreEqual(MenuAction.SettingsChanged, model.Press(MenuControlId.RowingRealistic, settings));
            Assert.AreEqual(RowingStyle.Realistic, settings.rowing);
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.RowingRealistic, settings));
        }

        [Test]
        public void SetSlider_SnapsToFivePercent()
        {
            // Master: the music / effects / voice sliders are hidden until they drive the mixer (review 2026-12-14).
            Assert.AreEqual(MenuAction.SettingsChanged, model.SetSlider(MenuControlId.MasterVolume, 0.62f, settings));
            Assert.AreEqual(0.6f, settings.masterVolume, 1e-4f);
        }

        [Test]
        public void SetSlider_SameStep_NoChange()
        {
            settings.masterVolume = 0.8f;
            Assert.AreEqual(MenuAction.None, model.SetSlider(MenuControlId.MasterVolume, 0.81f, settings));
        }

        [Test]
        public void Press_WhenClosed_DoesNothing()
        {
            model.Close();
            Assert.AreEqual(MenuAction.None, model.Press(MenuControlId.Continue, settings));
            Assert.AreEqual(MenuAction.None, model.Back());
        }
    }
}
