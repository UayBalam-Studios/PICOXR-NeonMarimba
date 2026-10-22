namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>Where the save file lives (TECH-08). Tests use an in-memory fake; the game uses <see cref="FileSaveStorage"/>.</summary>
    public interface ISaveStorage
    {
        /// <summary>The saved text, or false when there's no save yet (or it can't be read).</summary>
        bool TryRead(out string json);

        /// <summary>Replaces the save atomically. Returns false (and logs) on failure; never throws.</summary>
        bool Write(string json);

        /// <summary>Keeps a copy of an unreadable save before it's overwritten with defaults.</summary>
        void BackupCorrupt(string json);
    }
}
