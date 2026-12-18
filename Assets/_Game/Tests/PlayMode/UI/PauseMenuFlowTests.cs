using System.Collections;
using MyVrGame.Core.Flow;
using MyVrGame.Core.Pause;
using MyVrGame.Core.Settings;
using MyVrGame.Rowing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.UI.Tests
{
    // Requirements: docs/game/06-ui-ux.md "Screens and panels", "Placement and size (menu)", "Guide cards" — the
    // shipped Persistent scene (built by MenuBuilder / SceneBuilder) with the first content scene, driven through the
    // ray seam (no headset).
    public class PauseMenuFlowTests
    {
        private PauseController pause;
        private PauseMenuView menu;
        private SettingsService settings;
        private GuideCardDirector guides;
        private Transform head;
        private RowingStyle rowingBefore;
        private float masterBefore;
        private readonly System.Collections.Generic.List<string> otherErrors = new System.Collections.Generic.List<string>();

        // The Linux Editor has no OVRPlugin native library (docs/agent memory: Linux machine): the real XR rig in the
        // Persistent scene logs DllNotFoundException every frame there. Only that exact error is tolerated; any other
        // error or exception still fails the test (checked in TearDown).
        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }
            if (Application.platform == RuntimePlatform.LinuxEditor && message.Contains("DllNotFoundException: OVRPlugin"))
            {
                return;
            }
            otherErrors.Add(message);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            otherErrors.Clear();
            Application.logMessageReceived += OnLog;
            LogAssert.ignoreFailingMessages = true;
            SceneManager.LoadScene("Persistent", LoadSceneMode.Single);
            yield return null;
            GameFlow flow = Object.FindFirstObjectByType<GameFlow>();
            Assert.IsNotNull(flow, "Persistent scene has a GameFlow");
            float until = Time.realtimeSinceStartup + 30f;
            while ((flow.IsBusy || flow.CurrentScene.Length == 0) && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            // Since 2026-12-14 the chapter opens on the start screen (the panel in its start mode): these tests are about
            // the in-game pause menu, so put the chapter in the boat, as after pressing Start.
            flow.SimulateChapterState(MyVrGame.Core.Flow.ChapterState.IntoBoat);
            yield return null;
            pause = Object.FindFirstObjectByType<PauseController>();
            menu = Object.FindFirstObjectByType<PauseMenuView>();
            settings = Object.FindFirstObjectByType<SettingsService>();
            guides = Object.FindFirstObjectByType<GuideCardDirector>();
            head = Camera.main != null ? Camera.main.transform : null;
            Assert.IsNotNull(pause);
            Assert.IsNotNull(menu);
            Assert.IsNotNull(settings);
            Assert.IsNotNull(guides);
            Assert.IsNotNull(head);
            rowingBefore = settings.Current.rowing;
            masterBefore = settings.Current.masterVolume;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (menu != null)
            {
                menu.StopSimulation();
            }
            if (settings != null)
            {
                // Leave the Editor's settings.json as it was.
                settings.Current.rowing = rowingBefore;
                settings.Current.masterVolume = masterBefore;
                settings.NotifyChanged();
                settings.Save();
            }
            if (pause != null)
            {
                pause.SetReason(PauseReason.Menu, false);
            }
            Time.timeScale = 1f;
            yield return null;
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            Assert.IsEmpty(otherErrors, "errors other than the Linux OVRPlugin one: " + string.Join(" | ", otherErrors));
        }

        [Test]
        public void ApplyingIntro_ClearsMenuPressedDuringFadeAndKeepsFocusPause()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            flow.SimulateChapterState(ChapterState.StartScreen);
            pause.SetReason(PauseReason.Menu, true);
            pause.SetReason(PauseReason.FocusLost, true);
            try
            {
                flow.SimulateChapterState(ChapterState.Intro);
                Assert.IsFalse(pause.MenuOpen);
                Assert.IsTrue(pause.IsPaused);
            }
            finally { pause.SetReason(PauseReason.FocusLost, false); }
            Assert.IsFalse(pause.IsPaused);
        }

        private IEnumerator Press(MenuControlId id)
        {
            Assert.IsTrue(menu.TryGetControlPoint(id, out Vector3 target), id.ToString());
            Vector3 dir = target - head.position;
            menu.SimulatePointer(head.position, dir, 0f);
            yield return null;
            Assert.AreEqual(id, menu.Hovered, "ray hovers " + id);
            menu.SimulatePointer(head.position, dir, 1f);
            yield return null;
            menu.SimulatePointer(head.position, dir, 0f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MenuButton_OpensPausedPanelInFront()
        {
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            Assert.IsTrue(menu.PanelVisible);
            Assert.AreEqual(0f, Time.timeScale, "the game is paused behind the menu");
            Assert.AreEqual(MenuPage.Settings, menu.Model.Page);
            Vector3 toPanel = menu.PanelTransform.position - head.position;
            Assert.AreEqual(1.4f, toPanel.magnitude, 0.05f, "06-ui-ux.md: 1.4 m from the head");
            Assert.Less(toPanel.y, 0f, "panel centre below eye level");
        }

        [UnityTest]
        public IEnumerator Ray_SwitchesPagesAndContinueResumes()
        {
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            yield return Press(MenuControlId.Controls);
            Assert.AreEqual(MenuPage.Controls, menu.Model.Page);
            yield return Press(MenuControlId.Settings);
            Assert.AreEqual(MenuPage.Settings, menu.Model.Page);
            // 2026-12-14: hidden volume sliders take their row labels with them; Master stays.
            foreach (MenuControl c in menu.GetComponentsInChildren<MenuControl>(true))
            {
                if (c.Id == MenuControlId.MusicVolume || c.Id == MenuControlId.EffectsVolume || c.Id == MenuControlId.VoiceVolume)
                {
                    Assert.IsFalse(c.Label.gameObject.activeInHierarchy, c.Id + " label hidden");
                }
                else if (c.Id == MenuControlId.MasterVolume)
                {
                    Assert.IsTrue(c.Label.gameObject.activeInHierarchy, "Master Volume label shown");
                }
            }
            yield return Press(MenuControlId.Continue);
            Assert.IsFalse(menu.PanelVisible);
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SettingsAndControls_RenderEveryLabelInsideItsBox()
        {
            guides.ResetRun();
            for (int i = 1; i <= 9; i++)
            {
                string id = "G0" + i;
                Assert.IsTrue(guides.Request(id, false));
                guides.Tick(0f);
                guides.Done(id);
                guides.Tick(4f);
                guides.Tick(1f);
                guides.Tick(1f);
            }
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            CheckTextBounds();
            yield return Press(MenuControlId.Controls);
            Assert.AreEqual(9, guides.SeenCount);
            CheckTextBounds();
            yield return Press(MenuControlId.Graphics);
            CheckTextBounds();
            yield return Press(MenuControlId.RestartCheckpoint);
            CheckTextBounds();
        }

        private void CheckTextBounds()
        {
            foreach (var label in menu.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                if (string.IsNullOrWhiteSpace(label.text)) continue;
                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing, label.text);
                var box = label.rectTransform.rect;
                var bounds = label.textBounds;
                Assert.LessOrEqual(bounds.size.x, box.width + 1f, label.text);
                Assert.LessOrEqual(bounds.size.y, box.height + 1f, label.text);
            }
        }

        [UnityTest]
        public IEnumerator Ray_RowingRealistic_AppliesToOarsAndSaves()
        {
            // The chapter opens on the 360 intro (no boat): bring in the sea scene, which carries BoatRig.
            yield return SceneManager.LoadSceneAsync("Sea1", LoadSceneMode.Additive);
            // The rig moves onto the boat seat over the next frames: let it settle before the menu is placed.
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            head = Camera.main != null ? Camera.main.transform : head;
            OarRig oars = Object.FindFirstObjectByType<OarRig>();
            Assert.IsNotNull(oars, "the sea scene has the boat");
            settings.Current.rowing = RowingStyle.Easy;
            settings.NotifyChanged();
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            int saves = settings.SaveCount;
            yield return Press(MenuControlId.RowingRealistic);
            Assert.AreEqual(RowingStyle.Realistic, settings.Current.rowing);
            Assert.AreEqual(RowingStyle.Realistic, oars.Style, "applied live through the settings anchor");
            Assert.AreEqual(saves + 1, settings.SaveCount, "written to settings.json on change");
        }

        [UnityTest]
        public IEnumerator Ray_DragMasterSlider_SetsListenerVolumeAndSavesOnRelease()
        {
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            int saves = settings.SaveCount;
            Assert.IsTrue(menu.TryGetSliderPoint(MenuControlId.MasterVolume, 0.9f, out Vector3 start));
            Assert.IsTrue(menu.TryGetSliderPoint(MenuControlId.MasterVolume, 0.5f, out Vector3 end));
            menu.SimulatePointer(head.position, start - head.position, 1f);
            yield return null;
            menu.SimulatePointer(head.position, end - head.position, 1f);
            yield return null;
            Assert.AreEqual(0.5f, settings.Current.masterVolume, 0.026f);
            Assert.AreEqual(settings.Current.masterVolume, AudioListener.volume, 1e-4f);
            Assert.AreEqual(saves, settings.SaveCount, "no file write while dragging");
            menu.SimulatePointer(head.position, end - head.position, 0f);
            yield return null;
            Assert.AreEqual(saves + 1, settings.SaveCount, "one write when the drag ends");
        }

        [UnityTest]
        public IEnumerator NewJourney_StaysPausedBehindTheLoadFade_UntilSceneLoaded()
        {
            // Review 2026-12-12 (BLOCKING): the resume recenter fade must not clear the view while GameFlow loads.
            GameFlow flow = Object.FindFirstObjectByType<GameFlow>();
            ScreenFader fader = Object.FindFirstObjectByType<ScreenFader>();
            Assert.IsNotNull(fader);
            guides.Request("G01", false);
            yield return null;
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            yield return Press(MenuControlId.NewJourney);
            yield return Press(MenuControlId.ConfirmYes);
            Assert.IsFalse(menu.PanelVisible, "panel hides at once");
            Assert.IsTrue(pause.IsPaused, "still paused while the scene changes");
            Assert.AreEqual(0, guides.SeenCount, "new run: nothing seen");
            float last = fader.Alpha;
            bool started = false;
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                started |= flow.IsBusy;
                if (started && !flow.IsBusy)
                {
                    break;
                }
                if (flow.IsBusy && fader.Alpha >= 0.999f)
                {
                    Assert.IsTrue(pause.IsPaused, "no resume before the new scene is in");
                }
                if (!started || fader.Alpha < 0.999f)
                {
                    last = fader.Alpha;
                    continue;
                }
                Assert.GreaterOrEqual(fader.Alpha, last - 1e-4f, "view never clears while the scene loads");
                last = fader.Alpha;
            }
            Assert.IsTrue(started, "GameFlow loaded the first scene");
            Assert.AreEqual(ChapterScenes.Intro, flow.CurrentScene);
            Assert.AreEqual(ChapterState.Intro, flow.ChapterState);
            Assert.Less(Object.FindFirstObjectByType<Story.IntroDirector>().PlayTime, 1f);
            Assert.IsFalse(pause.IsPaused, "resumed once the scene was loaded");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RestartCheckpoint_ReseatsThePlayerInAFreshBoat()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            flow.SimulateChapterState(ChapterState.Intro);
            flow.Signal(ChapterSignal.IntroFinished);
            yield return WaitForLoad(flow);
            var before = Object.FindFirstObjectByType<Boat.BoatBody>();
            Assert.IsNotNull(before);
            Vector3 launch = before.transform.position;
            flow.Signal(ChapterSignal.TutorialFinished);
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            yield return Press(MenuControlId.RestartCheckpoint);
            yield return Press(MenuControlId.ConfirmYes);
            yield return WaitForLoad(flow);
            Assert.IsTrue(before == null);
            Assert.AreEqual(ChapterScenes.Sea, flow.CurrentScene);
            Assert.AreEqual(ChapterState.IntoBoat, flow.ChapterState);
            var boat = Object.FindFirstObjectByType<Boat.BoatBody>();
            Assert.IsNotNull(boat);
            Assert.Less(Vector3.Distance(launch, boat.transform.position), .5f);
            Assert.IsFalse(pause.IsPaused);
        }

        [UnityTest]
        public IEnumerator RestartCheckpoint_ReloadsTheRoomAndKeepsSettingsAndLearnedCards()
        {
            GameFlow flow = Object.FindFirstObjectByType<GameFlow>();
            flow.Signal(ChapterSignal.BoatDocked);
            yield return WaitForLoad(flow);
            var before = Object.FindFirstObjectByType<Puzzle.LampPuzzleController>();
            Assert.IsNotNull(before);
            guides.ResetRun();
            guides.Request("G01", false);
            yield return null;
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            yield return Press(MenuControlId.RestartCheckpoint);
            yield return Press(MenuControlId.ConfirmNo);
            Assert.IsTrue(menu.PanelVisible);
            Assert.IsFalse(flow.IsBusy);
            yield return Press(MenuControlId.RestartCheckpoint);
            yield return Press(MenuControlId.ConfirmYes);
            Assert.IsTrue(pause.IsPaused);
            Assert.IsFalse(menu.PanelVisible);
            flow.Signal(ChapterSignal.NewJourney); // Double press while fading cannot change the destination.
            yield return WaitForLoad(flow);
            Assert.IsTrue(before == null, "stuck objects were unloaded");
            Assert.IsNotNull(Object.FindFirstObjectByType<Puzzle.LampPuzzleController>());
            Assert.AreEqual(ChapterState.Puzzle, flow.ChapterState);
            Assert.AreEqual(ChapterScenes.LampRoom, flow.CurrentScene);
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual("G01", guides.SeenCard(0).Id);
            Assert.AreEqual(masterBefore, settings.Current.masterVolume);
        }

        private static IEnumerator WaitForLoad(GameFlow flow)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (flow.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(flow.IsBusy);
        }

        [UnityTest]
        public IEnumerator Quit_AsksFirst_NoCancels()
        {
            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            yield return Press(MenuControlId.Quit);
            Assert.AreEqual(MenuConfirm.Quit, menu.Model.Confirm);
            yield return Press(MenuControlId.ConfirmNo);
            Assert.AreEqual(MenuConfirm.None, menu.Model.Confirm);
            Assert.IsTrue(menu.PanelVisible);
        }

        [UnityTest]
        public IEnumerator GuideCard_G01_ShowsInFrontLeft_HidesWhilePaused_ListedInControls()
        {
            guides.ResetRun();
            Assert.IsTrue(guides.Request("G01", false));
            for (int i = 0; i < 40; i++)
            {
                yield return null;
            }
            Assert.IsNotNull(guides.CurrentCard);
            Assert.AreEqual("G01", guides.CurrentCard.Id);
            Assert.AreEqual("TALK TO FATHER", guides.View.TitleText);
            Assert.IsTrue(guides.View.Visible);
            Vector3 toCard = guides.View.transform.position - head.position;
            Assert.AreEqual(1.3f / Mathf.Cos(12f * Mathf.Deg2Rad), toCard.magnitude, 0.08f, "1.2–1.5 m from the eye");
            Assert.Less(toCard.y, 0f, "below eye level");

            pause.SetReason(PauseReason.Menu, true);
            yield return null;
            Assert.IsFalse(guides.View.Visible, "cards hide while paused");
            yield return Press(MenuControlId.Controls);
            Assert.AreEqual(1, guides.SeenCount, "Controls page lists the seen card");
            pause.SetReason(PauseReason.Menu, false);
            yield return null;
            yield return null;
            Assert.IsTrue(guides.View.Visible, "the card comes back on resume");
        }
    }
}
