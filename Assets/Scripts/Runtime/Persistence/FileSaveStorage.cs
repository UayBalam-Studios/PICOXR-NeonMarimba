using System;
using System.IO;
using System.Text;
using UayBalam.NeonMarimba.Core;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>
    /// The save file on disk (TECH-08): <c>neonmarimba_save_v1.json</c> in <c>Application.persistentDataPath</c>. Writes
    /// go to a .tmp file that is flushed to disk and then replaces the save, so a crash mid-write leaves the old save
    /// (or the finished .tmp, which a later read recovers). Unreadable saves are copied to
    /// <c>neonmarimba_save_v1.corrupt.json</c>. IO errors are logged, never thrown into gameplay.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        public const string FileName = "neonmarimba_save_v1.json";
        public const string CorruptFileName = "neonmarimba_save_v1.corrupt.json";

        static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public FileSaveStorage(string directory)
        {
            SavePath = Path.Combine(directory, FileName);
            TempPath = SavePath + ".tmp";
            CorruptPath = Path.Combine(directory, CorruptFileName);
        }

        public string SavePath { get; }
        public string TempPath { get; }
        public string CorruptPath { get; }

        public bool TryRead(out string json)
        {
            json = null;
            try
            {
                if (File.Exists(SavePath))
                {
                    json = File.ReadAllText(SavePath, Utf8NoBom);
                    return true;
                }

                // A write that finished the .tmp but not the replace.
                if (!File.Exists(TempPath)) return false;

                Log.Warning($"Save missing; recovering from {TempPath}.");
                json = File.ReadAllText(TempPath, Utf8NoBom);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log.Warning($"Couldn't read the save ({e.Message}); using defaults.");
                return false;
            }
        }

        public bool Write(string json)
        {
            try
            {
                byte[] bytes = Utf8NoBom.GetBytes(json);
                using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (!File.Exists(SavePath))
                {
                    File.Move(TempPath, SavePath);
                    return true;
                }

                try
                {
                    File.Replace(TempPath, SavePath, null);
                }
                catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
                {
                    File.Copy(TempPath, SavePath, true);
                    File.Delete(TempPath);
                }

                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log.Warning($"Couldn't write the save ({e.Message}).");
                return false;
            }
        }

        public void BackupCorrupt(string json)
        {
            try
            {
                File.WriteAllText(CorruptPath, json ?? string.Empty, Utf8NoBom);
                Log.Warning($"Unreadable save backed up to {CorruptPath}; using defaults.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log.Warning($"Couldn't back up the unreadable save ({e.Message}).");
            }
        }
    }
}
