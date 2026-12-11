using System;
using System.IO;
using MyVrGame.Core.Save;
using UnityEngine;

namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// Loads and saves <see cref="GameSettings"/> as JSON (atomic write). Load order: main file, then the ".bak"
    /// left by <see cref="AtomicFile"/>, then defaults; <see cref="LastLoadWasReset"/> is true only when both files
    /// were unreadable. A corrupt main file is renamed to "settings.json.corrupt" during load, and a file from a newer
    /// build is copied to "settings.json.newer", both before any write can replace the backup.
    /// </summary>
    public sealed class GameSettingsStore
    {
        /// <summary>Suffix of a corrupt main file that was moved aside.</summary>
        public const string CorruptSuffix = ".corrupt";
        /// <summary>Suffix of the copy of a file written by a newer build.</summary>
        public const string NewerSuffix = ".newer";

        private readonly string path;

        public GameSettingsStore(string directory, string fileName = "settings.json")
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("Settings directory is empty.", nameof(directory));
            }
            path = Path.Combine(directory, fileName);
        }

        /// <summary>True when the last <see cref="Load"/> found no readable file (main and backup) and used defaults.</summary>
        public bool LastLoadWasReset { get; private set; }

        /// <summary>Full path of the settings file.</summary>
        public string FilePath => path;

        /// <summary>Read the settings, or the defaults when there is no file yet.</summary>
        public GameSettings Load(string headsetModel = null)
        {
            LastLoadWasReset = false;
            bool mainExists = File.Exists(path);
            if (mainExists)
            {
                ReadState state = TryRead(path, out GameSettings main);
                if (state == ReadState.Ok)
                {
                    main.Sanitize(headsetModel);
                    return main;
                }
                Quarantine(state);
            }
            if (TryRead(path + AtomicFile.BackupSuffix, out GameSettings backup) == ReadState.Ok)
            {
                backup.Sanitize(headsetModel);
                return backup;
            }
            LastLoadWasReset = mainExists;
            return GameSettings.CreateDefault();
        }

        /// <summary>Sanitize and write the settings.</summary>
        public void Save(GameSettings settings, string headsetModel = null)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }
            settings.Sanitize(headsetModel);
            if (File.Exists(path))
            {
                // A file nobody loaded first must not overwrite a good backup either.
                Quarantine(TryRead(path, out _));
            }
            AtomicFile.WriteAllText(path, JsonUtility.ToJson(settings, true));
        }

        private enum ReadState
        {
            Ok,
            Corrupt,
            Newer,
        }

        private void Quarantine(ReadState state)
        {
            if (state == ReadState.Corrupt)
            {
                AtomicFile.MoveReplace(path, path + CorruptSuffix);
            }
            else if (state == ReadState.Newer)
            {
                File.Copy(path, path + NewerSuffix, true);
            }
        }

        private static ReadState TryRead(string file, out GameSettings settings)
        {
            settings = null;
            if (!AtomicFile.TryReadAllText(file, out string json) || string.IsNullOrWhiteSpace(json))
            {
                return ReadState.Corrupt;
            }
            try
            {
                settings = JsonUtility.FromJson<GameSettings>(json);
            }
            catch (ArgumentException)
            {
                settings = null;
            }
            if (settings == null)
            {
                return ReadState.Corrupt;
            }
            if (settings.version > GameSettings.CurrentVersion)
            {
                settings = null;
                return ReadState.Newer;
            }
            return ReadState.Ok;
        }
    }
}
