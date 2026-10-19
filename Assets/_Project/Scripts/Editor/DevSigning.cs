using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor
{
    /// <summary>
    /// Loads the local development keystore (Keystores/dev-signing.json, created by
    /// scripts/create-dev-keystore.ps1) into the Android PlayerSettings on every editor load. Unity never saves
    /// keystore passwords, and PICO Project Validation fails Android builds without them. See docs/SIGNING.md.
    /// </summary>
    [InitializeOnLoad]
    public static class DevSigning
    {
        public const string ConfigPath = "Keystores/dev-signing.json";

        [Serializable]
        class Config
        {
            public string keystorePath;
            public string keystorePass;
            public string keyAlias;
            public string keyPass;
        }

        static DevSigning() => Apply();

        /// <summary>Applies the dev signing config if it exists. Returns true when Android signing is configured.</summary>
        public static bool Apply()
        {
            if (!File.Exists(ConfigPath)) return false;

            Config config = JsonUtility.FromJson<Config>(File.ReadAllText(ConfigPath));
            if (config == null || string.IsNullOrEmpty(config.keystorePath) || string.IsNullOrEmpty(config.keystorePass) ||
                string.IsNullOrEmpty(config.keyAlias) || string.IsNullOrEmpty(config.keyPass))
            {
                Debug.LogError($"[Signing] {ConfigPath} is incomplete. Recreate it with scripts/create-dev-keystore.ps1 -Force.");
                return false;
            }

            if (!File.Exists(config.keystorePath))
            {
                Debug.LogError($"[Signing] Keystore '{config.keystorePath}' from {ConfigPath} not found.");
                return false;
            }

            // Only touch the serialized fields when they differ, so ProjectSettings.asset isn't dirtied on every load.
            if (!PlayerSettings.Android.useCustomKeystore) PlayerSettings.Android.useCustomKeystore = true;
            if (PlayerSettings.Android.keystoreName != config.keystorePath) PlayerSettings.Android.keystoreName = config.keystorePath;
            if (PlayerSettings.Android.keyaliasName != config.keyAlias) PlayerSettings.Android.keyaliasName = config.keyAlias;
            PlayerSettings.Android.keystorePass = config.keystorePass;
            PlayerSettings.Android.keyaliasPass = config.keyPass;
            return true;
        }
    }
}
