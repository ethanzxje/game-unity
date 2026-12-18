using System.IO;
using MyVrGame.Core.Settings;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    public sealed class GameSettingsTests
    {
        [Test]
        public void TierPending_BeforeXrThenXrUp_PendingUntilApplied()
        {
            // Review 2026-12-14: a start before XR is up must apply the tier once XR runs (players only).
            var low = MyVrGame.Core.Settings.QualityTier.Low;
            Assert.IsFalse(MyVrGame.Core.Settings.QualityTierValues.TierPending(-1, low, false, false), "XR not up yet");
            Assert.IsTrue(MyVrGame.Core.Settings.QualityTierValues.TierPending(-1, low, false, true), "XR up: apply");
            Assert.IsFalse(MyVrGame.Core.Settings.QualityTierValues.TierPending((int)low, low, false, true), "applied");
            Assert.IsFalse(MyVrGame.Core.Settings.QualityTierValues.TierPending(-1, low, true, true), "never in the Editor");
        }

        [Test]
        public void SetsEyeScale_PlayerWithXrOnly_NotInTheEditor()
        {
            // 2026-12-14: in the Editor the scale has no effect and re-setting it is the suspect for the XR shutdown crash.
            Assert.IsTrue(MyVrGame.Core.Settings.QualityTierValues.SetsEyeScale(false, true));
            Assert.IsFalse(MyVrGame.Core.Settings.QualityTierValues.SetsEyeScale(true, true));
            Assert.IsFalse(MyVrGame.Core.Settings.QualityTierValues.SetsEyeScale(false, false));
        }

        private string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "settings-tests-" + System.Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void CreateDefault_OnFootVignette_Low()
        {
            // 07-comfort.md "Vignette on foot": Low by default (user 2026-12-12); the boat vignette stays Off.
            GameSettings s = GameSettings.CreateDefault();
            Assert.AreEqual(VignetteLevel.Low, s.onFootVignette);
            Assert.AreEqual(VignetteLevel.Off, s.vignette);
        }

        [Test]
        public void Sanitize_InvalidWalkDirection_BecomesLook()
        {
            GameSettings s = GameSettings.CreateDefault();
            Assert.AreEqual(WalkDirection.Look, s.walkDirection, "07-comfort.md: walk where the head looks by default");
            s.walkDirection = (WalkDirection)7;
            s.Sanitize();
            Assert.AreEqual(WalkDirection.Look, s.walkDirection);
        }

        [Test]
        public void Sanitize_InvalidOnFootVignette_BecomesLow()
        {
            GameSettings s = GameSettings.CreateDefault();
            s.onFootVignette = (VignetteLevel)42;
            s.Sanitize();
            Assert.AreEqual(VignetteLevel.Low, s.onFootVignette);
        }

        [Test]
        public void Load_NoFile_ReturnsDefaults()
        {
            var store = new GameSettingsStore(dir);
            GameSettings s = store.Load();
            // 07-comfort.md "Settings (Foundation scope)" defaults.
            Assert.AreEqual(TurnMode.None, s.turnMode, "no stick turning in v1");
            Assert.AreEqual(VignetteLevel.Off, s.vignette);
            Assert.AreEqual(BoatMotionLevel.None, s.boatMotion);
            Assert.AreEqual(PaddlingMode.Physical, s.paddling);
            Assert.AreEqual(RowingStyle.Easy, s.rowing, "02-gameplay.md Rowing: Easy is the default, Realistic the option");
            Assert.AreEqual(Handedness.Auto, s.dominantHand);
            Assert.AreEqual(QualityTier.Auto, s.qualityTier, "first launch: resolved to the device default once");
            Assert.AreEqual(GameSettings.CurrentVersion, s.version);
            Assert.IsFalse(store.LastLoadWasReset);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var store = new GameSettingsStore(dir);
            GameSettings s = GameSettings.CreateDefault();
            s.vignette = VignetteLevel.High;
            s.dominantHand = Handedness.Left;
            s.musicVolume = 0.25f;
            s.language = "vi";
            store.Save(s);

            GameSettings loaded = store.Load();
            Assert.AreEqual(VignetteLevel.High, loaded.vignette);
            Assert.AreEqual(Handedness.Left, loaded.dominantHand);
            Assert.AreEqual(0.25f, loaded.musicVolume, 1e-4f);
            Assert.AreEqual("vi", loaded.language);
        }

        [Test]
        public void Sanitize_OutOfRangeValues_AreClamped()
        {
            GameSettings s = GameSettings.CreateDefault();
            s.masterVolume = 3f;
            s.snapTurnDegrees = 500f;
            s.turnMode = (TurnMode)99;
            s.boatMotion = (BoatMotionLevel)7;
            s.qualityTier = (QualityTier)9;
            s.Sanitize();
            Assert.AreEqual(1f, s.masterVolume, 1e-6f);
            Assert.LessOrEqual(s.snapTurnDegrees, 90f);
            Assert.AreEqual(TurnMode.None, s.turnMode);
            Assert.AreEqual(BoatMotionLevel.None, s.boatMotion, "invalid → the comfort default");
            Assert.AreEqual(QualityTier.Medium, s.qualityTier);
        }

        [Test]
        public void Load_VersionOneWithRetiredCaptionFlag_PreservesOtherSettings()
        {
            Directory.CreateDirectory(dir);
            var store = new GameSettingsStore(dir);
            File.WriteAllText(store.FilePath, "{\"version\":1,\"subtitles\":false,\"voiceVolume\":0.35,\"language\":\"vi\"}");
            var settings = store.Load();
            Assert.IsFalse(store.LastLoadWasReset);
            Assert.AreEqual(.35f, settings.voiceVolume, .0001f);
            Assert.AreEqual("vi", settings.language);
            store.Save(settings);
            StringAssert.DoesNotContain("subtitles", File.ReadAllText(store.FilePath));
        }

        [Test]
        public void Load_CorruptFile_ResetsAndReports()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "settings.json"), "{ broken");
            var store = new GameSettingsStore(dir);
            GameSettings s = store.Load();
            Assert.IsTrue(store.LastLoadWasReset);
            Assert.AreEqual(TurnMode.None, s.turnMode);
        }

        [Test]
        public void ForDevice_Quest3S_ReturnsMedium()
        {
            Assert.AreEqual(QualityTier.Medium, QualityTierDefaults.ForDevice("Meta Quest 3S"));
            Assert.AreEqual(QualityTier.Medium, QualityTierDefaults.ForDevice("quest 3s"));
            Assert.AreEqual(QualityTier.Medium, QualityTierDefaults.ForDevice("Meta Quest 3"));
        }

        [Test]
        public void ForDevice_Unknown_ReturnsMedium()
        {
            Assert.AreEqual(QualityTier.Medium, QualityTierDefaults.ForDevice(null));
            Assert.AreEqual(QualityTier.Medium, QualityTierDefaults.ForDevice(""));
            Assert.AreEqual(QualityTier.Medium, QualityTierDefaults.ForDevice("Some Headset"));
        }

        [Test]
        public void Resolve_Auto_ChangesOnceThenNoOp()
        {
            GameSettings s = GameSettings.CreateDefault();
            Assert.IsTrue(QualityTierDefaults.Resolve(s, "Meta Quest 3"));
            Assert.AreEqual(QualityTier.Medium, s.qualityTier);
            Assert.IsFalse(QualityTierDefaults.Resolve(s, "Meta Quest 3"));
        }

        [Test]
        public void Load_TierAuto_AppliesDeviceDefaultOnce()
        {
            var store = new GameSettingsStore(dir);
            GameSettings s = store.Load();
            Assert.AreEqual(QualityTier.Auto, s.qualityTier);
            Assert.IsTrue(QualityTierDefaults.Resolve(s, "Meta Quest 3S"));
            store.Save(s);

            GameSettings again = store.Load();
            Assert.AreEqual(QualityTier.Medium, again.qualityTier);
            Assert.IsFalse(QualityTierDefaults.Resolve(again, "Meta Quest 3S"));
        }

        [Test]
        public void Sanitize_HighOn3S_CapsToMedium()
        {
            GameSettings s = GameSettings.CreateDefault();
            s.qualityTier = QualityTier.High;
            s.Sanitize("Meta Quest 3S");
            Assert.AreEqual(QualityTier.Medium, s.qualityTier);

            s.qualityTier = QualityTier.High;
            s.Sanitize("Meta Quest 3");
            Assert.AreEqual(QualityTier.High, s.qualityTier);
        }

        [Test]
        public void Sanitize_V1_ForcesTurnModeNone()
        {
            GameSettings s = GameSettings.CreateDefault();
            s.turnMode = TurnMode.Smooth;
            s.Sanitize();
            Assert.AreEqual(TurnMode.None, s.turnMode);
        }

        [Test]
        public void Sanitize_NaNVolume_ResetsToDefault()
        {
            GameSettings s = GameSettings.CreateDefault();
            s.masterVolume = float.NaN;
            s.musicVolume = float.PositiveInfinity;
            s.snapTurnDegrees = float.NaN;
            s.heightOffsetMeters = float.NegativeInfinity;
            s.Sanitize();
            Assert.AreEqual(1f, s.masterVolume, 1e-6f);
            Assert.AreEqual(0.8f, s.musicVolume, 1e-6f);
            Assert.AreEqual(45f, s.snapTurnDegrees, 1e-6f);
            Assert.AreEqual(0f, s.heightOffsetMeters, 1e-6f);
        }

        [Test]
        public void Load_CorruptSettings_UsesBackup()
        {
            var store = new GameSettingsStore(dir);
            GameSettings a = GameSettings.CreateDefault();
            a.language = "vi";
            store.Save(a);
            GameSettings b = GameSettings.CreateDefault();
            b.language = "en";
            store.Save(b);
            File.WriteAllText(store.FilePath, "{ broken");

            GameSettings loaded = store.Load();
            Assert.AreEqual("vi", loaded.language);
            Assert.IsFalse(store.LastLoadWasReset);
        }

        [Test]
        public void Load_CorruptSettings_RenamedToCorruptBeforeNextSave()
        {
            var store = new GameSettingsStore(dir);
            GameSettings a = GameSettings.CreateDefault();
            a.language = "vi";
            store.Save(a);
            a.language = "en";
            store.Save(a);
            File.WriteAllText(store.FilePath, "{ broken");

            GameSettings loaded = store.Load();
            Assert.IsFalse(File.Exists(store.FilePath));
            Assert.AreEqual("{ broken", File.ReadAllText(store.FilePath + ".corrupt"));

            store.Save(loaded);
            Assert.AreEqual("vi", store.Load().language, "good backup survived the next save");
        }

        [Test]
        public void Load_CorruptSettingsAndNoBackup_ResetsAndReports()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "settings.json"), "{ broken");
            var store = new GameSettingsStore(dir);
            store.Load();
            Assert.IsTrue(store.LastLoadWasReset);
        }

        [Test]
        public void Load_NewerSettingsVersion_KeepsNewerCopy()
        {
            Directory.CreateDirectory(dir);
            string newer = "{\"version\":" + (GameSettings.CurrentVersion + 1) + ",\"language\":\"fr\"}";
            File.WriteAllText(Path.Combine(dir, "settings.json"), newer);
            var store = new GameSettingsStore(dir);

            GameSettings s = store.Load();
            Assert.AreEqual("", s.language, "defaults, not the newer file");
            Assert.AreEqual(newer, File.ReadAllText(store.FilePath + ".newer"));

            store.Save(s);
            Assert.AreEqual(newer, File.ReadAllText(store.FilePath + ".newer"));
        }
    }
}
