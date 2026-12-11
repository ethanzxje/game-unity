using System;
using System.IO;
using UnityEngine;

namespace MyVrGame.Core.Save
{
    /// <summary>
    /// Reads and writes the save game as versioned JSON in one folder (in the game:
    /// <c>Application.persistentDataPath</c>; in tests: a temp folder). Plain C#: no scene access.
    /// </summary>
    public sealed class SaveStore
    {
        /// <summary>Suffix of a corrupt main file that was moved aside.</summary>
        public const string CorruptSuffix = ".corrupt";
        /// <summary>Suffix of the copy of a save written by a newer build.</summary>
        public const string NewerSuffix = ".newer";

        private readonly string path;

        public SaveStore(string directory, string fileName = "save.json")
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("Save directory is empty.", nameof(directory));
            }
            path = Path.Combine(directory, fileName);
        }

        /// <summary>Full path of the save file.</summary>
        public string FilePath => path;

        /// <summary>Write the save atomically (the previous save stays as backup).</summary>
        public void Save(SaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }
            if (File.Exists(path))
            {
                // Never let a corrupt or newer main file replace a good backup, even if nobody loaded first.
                Quarantine(TryParse(path, out _));
            }
            data.version = SaveData.CurrentVersion;
            AtomicFile.WriteAllText(path, JsonUtility.ToJson(data, true));
        }

        /// <summary>
        /// Load and upgrade the save. A newer-version main file returns NewerVersion (checked before the backup, so an
        /// old backup never hides it). A corrupt main file is renamed to ".corrupt", then the backup is tried.
        /// </summary>
        public SaveLoadResult TryLoad(out SaveData data)
        {
            bool mainExists = File.Exists(path);
            if (mainExists)
            {
                ParseState state = TryParse(path, out data);
                if (state == ParseState.Ok)
                {
                    return SaveLoadResult.Loaded;
                }
                if (state == ParseState.Newer)
                {
                    data = null;
                    return SaveLoadResult.NewerVersion;
                }
                Quarantine(state);
            }
            if (TryParse(path + AtomicFile.BackupSuffix, out data) == ParseState.Ok)
            {
                return SaveLoadResult.RecoveredFromBackup;
            }
            data = null;
            return mainExists ? SaveLoadResult.Corrupt : SaveLoadResult.None;
        }

        /// <summary>Delete the save and its backup (new game / reset).</summary>
        public void Delete()
        {
            File.Delete(path);
            File.Delete(path + AtomicFile.BackupSuffix);
        }

        private enum ParseState
        {
            Ok,
            Corrupt,
            Newer,
        }

        private void Quarantine(ParseState state)
        {
            if (state == ParseState.Corrupt)
            {
                AtomicFile.MoveReplace(path, path + CorruptSuffix);
            }
            else if (state == ParseState.Newer)
            {
                File.Copy(path, path + NewerSuffix, true);
            }
        }

        private static ParseState TryParse(string file, out SaveData data)
        {
            data = null;
            if (!AtomicFile.TryReadAllText(file, out string json) || string.IsNullOrWhiteSpace(json))
            {
                return ParseState.Corrupt;
            }
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    return ParseState.Corrupt;
                }
                SaveMigrations.Upgrade(data);
                return ParseState.Ok;
            }
            catch (ArgumentException)
            {
                data = null;
                return ParseState.Corrupt;
            }
            catch (InvalidOperationException)
            {
                bool newer = data != null && data.version > SaveData.CurrentVersion;
                data = null;
                return newer ? ParseState.Newer : ParseState.Corrupt;
            }
        }
    }
}
