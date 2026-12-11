namespace MyVrGame.Core.Save
{
    /// <summary>Outcome of <see cref="SaveStore.TryLoad"/>; the caller tells the player about Corrupt.</summary>
    public enum SaveLoadResult
    {
        /// <summary>No save yet: start a new game.</summary>
        None,
        /// <summary>The save file was read and upgraded.</summary>
        Loaded,
        /// <summary>The save file was unreadable; the backup from the previous write was used.</summary>
        RecoveredFromBackup,
        /// <summary>Save and backup are unreadable; nothing was loaded (the corrupt main file was kept as ".corrupt").</summary>
        Corrupt,
        /// <summary>The save is from a newer build; nothing was loaded and the file is kept (copied to ".newer" before the next write).</summary>
        NewerVersion,
    }
}
