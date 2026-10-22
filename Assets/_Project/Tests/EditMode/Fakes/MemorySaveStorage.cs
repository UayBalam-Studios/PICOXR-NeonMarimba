using UayBalam.NeonMarimba.Persistence;

namespace UayBalam.NeonMarimba.Tests.Fakes
{
    /// <summary>An in-memory save slot that counts writes and backups.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        public string Json;
        public string Backup;
        public int Writes;
        public int Backups;

        public bool TryRead(out string json)
        {
            json = Json;
            return Json != null;
        }

        public bool Write(string json)
        {
            Json = json;
            Writes++;
            return true;
        }

        public void BackupCorrupt(string json)
        {
            Backup = json;
            Backups++;
        }
    }
}
