using System.IO;
using MyVrGame.Core.Save;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    public sealed class SaveStoreTests
    {
        private string dir;
        private SaveStore store;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "save-tests-" + System.Guid.NewGuid().ToString("N"));
            store = new SaveStore(dir);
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
        public void TryLoad_NoFile_ReturnsNone()
        {
            Assert.AreEqual(SaveLoadResult.None, store.TryLoad(out SaveData data));
            Assert.IsNull(data);
        }

        [Test]
        public void SaveThenLoad_RoundTripsFields()
        {
            SaveData d = SaveData.CreateNew();
            d.scene = "Level01";
            d.playSeconds = 12.5f;
            d.SetFlag("met_guide");
            store.Save(d);

            Assert.AreEqual(SaveLoadResult.Loaded, store.TryLoad(out SaveData loaded));
            Assert.AreEqual("Level01", loaded.scene);
            Assert.AreEqual(12.5f, loaded.playSeconds, 1e-4f);
            Assert.IsTrue(loaded.HasFlag("met_guide"));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
        }

        [Test]
        public void TryLoad_CorruptMainFile_UsesBackup()
        {
            SaveData first = SaveData.CreateNew();
            first.scene = "Level01";
            store.Save(first);
            SaveData second = SaveData.CreateNew();
            second.scene = "Level02";
            store.Save(second);
            File.WriteAllText(store.FilePath, "{ not json");

            Assert.AreEqual(SaveLoadResult.RecoveredFromBackup, store.TryLoad(out SaveData loaded));
            Assert.AreEqual("Level01", loaded.scene);
        }

        [Test]
        public void TryLoad_CorruptWithoutBackup_ReturnsCorrupt()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.FilePath, "{ not json");
            Assert.AreEqual(SaveLoadResult.Corrupt, store.TryLoad(out SaveData loaded));
            Assert.IsNull(loaded);
        }

        [Test]
        public void TryLoad_Version0File_IsMigrated()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.FilePath, "{\"scene\":\"Old\",\"playSeconds\":3.0}");
            Assert.AreEqual(SaveLoadResult.Loaded, store.TryLoad(out SaveData loaded));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
            Assert.AreEqual("Old", loaded.scene);
            Assert.IsNotNull(loaded.flags);
        }

        [Test]
        public void Upgrade_NewerVersion_Throws()
        {
            var d = new SaveData { version = SaveData.CurrentVersion + 1 };
            Assert.Throws<System.InvalidOperationException>(() => SaveMigrations.Upgrade(d));
        }

        [Test]
        public void TryLoad_NewerVersion_ReturnsNewerVersionAndKeepsFile()
        {
            SaveData old = SaveData.CreateNew();
            old.scene = "Old";
            store.Save(old);
            string newer = "{\"version\":" + (SaveData.CurrentVersion + 1) + ",\"scene\":\"Future\"}";
            File.WriteAllText(store.FilePath, newer);

            Assert.AreEqual(SaveLoadResult.NewerVersion, store.TryLoad(out SaveData loaded), "checked before the backup");
            Assert.IsNull(loaded);
            Assert.AreEqual(newer, File.ReadAllText(store.FilePath));

            store.Save(SaveData.CreateNew());
            Assert.AreEqual(newer, File.ReadAllText(store.FilePath + ".newer"), "kept before the first write");
        }

        [Test]
        public void TryLoad_CorruptMain_RenamedBeforeNextSave_KeepsGoodBackup()
        {
            SaveData first = SaveData.CreateNew();
            first.scene = "Level01";
            store.Save(first);
            SaveData second = SaveData.CreateNew();
            second.scene = "Level02";
            store.Save(second);
            File.WriteAllText(store.FilePath, "{ not json");

            Assert.AreEqual(SaveLoadResult.RecoveredFromBackup, store.TryLoad(out SaveData loaded));
            Assert.IsFalse(File.Exists(store.FilePath));
            Assert.AreEqual("{ not json", File.ReadAllText(store.FilePath + ".corrupt"));

            store.Save(loaded);
            File.WriteAllText(store.FilePath, "{ not json again");
            Assert.AreEqual(SaveLoadResult.RecoveredFromBackup, store.TryLoad(out SaveData again));
            Assert.AreEqual("Level01", again.scene, "backup was never overwritten by the corrupt file");
        }
    }
}
