using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Persistence
{
    public enum LoadStatus
    {
        /// <summary>No save yet: defaults.</summary>
        Missing,
        Loaded,

        /// <summary>Not parseable JSON: defaults, and the file is backed up.</summary>
        Corrupt,

        /// <summary>A version this build doesn't know: defaults, and the file is backed up.</summary>
        UnknownVersion,
    }

    /// <summary>
    /// JSON for <see cref="SaveData"/> (TECH-08), with JsonUtility. Loading reads the version first; a known version is
    /// overlaid onto the defaults, so fields missing from the file keep their default values.
    /// </summary>
    public static class SaveSerializer
    {
        public const int CurrentVersion = 1;

        [Serializable]
        sealed class VersionProbe
        {
            public int Version = -1;
        }

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        /// <summary>
        /// Parses <paramref name="json"/> over <paramref name="defaults"/> (which it fills in place and returns).
        /// Corrupt or unknown-version text leaves the defaults untouched.
        /// </summary>
        public static SaveData FromJson(string json, SaveData defaults, out LoadStatus status)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                status = LoadStatus.Corrupt;
                return defaults;
            }

            var probe = new VersionProbe();
            if (!TryOverwrite(json, probe))
            {
                status = LoadStatus.Corrupt;
                return defaults;
            }

            if (probe.Version != CurrentVersion)
            {
                status = LoadStatus.UnknownVersion;
                return defaults;
            }

            // Parse into a scratch copy so a failure halfway can't leave the defaults half-overwritten.
            var data = new SaveData { Settings = defaults.Settings.Clone(), Progress = defaults.Progress.Clone() };
            if (!TryOverwrite(json, data))
            {
                status = LoadStatus.Corrupt;
                return defaults;
            }

            status = LoadStatus.Loaded;
            return data;
        }

        /// <summary>Reads the save from storage; unreadable saves are backed up and replaced by the defaults.</summary>
        public static SaveData Load(ISaveStorage storage, SaveData defaults, out LoadStatus status)
        {
            if (!storage.TryRead(out string json))
            {
                status = LoadStatus.Missing;
                return defaults;
            }

            SaveData data = FromJson(json, defaults, out status);
            if (status == LoadStatus.Corrupt || status == LoadStatus.UnknownVersion) storage.BackupCorrupt(json);
            return data;
        }

        static bool TryOverwrite(string json, object target)
        {
            try
            {
                JsonUtility.FromJsonOverwrite(json, target);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
