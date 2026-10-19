using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor
{
    /// <summary>Command-line Android build (TECH-07).</summary>
    public static class BuildScript
    {
        public const string OutputPath = "Builds/NeonMarimba.apk";

        public static void BuildAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Fail("No enabled scenes in Build Settings.");
                return;
            }

            // PICO Project Validation fails Android builds without a keystore (docs/SIGNING.md).
            DevSigning.Apply();
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) ||
                string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                Fail("No Android signing configured. Run scripts/create-dev-keystore.ps1 (see docs/SIGNING.md).");
                return;
            }

            BuildOptions options = BuildOptions.None;
            if (Environment.GetEnvironmentVariable("NM_DEV_BUILD") == "1")
            {
                options |= BuildOptions.Development | BuildOptions.ConnectWithProfiler; // NM_DEV_BUILD (TECH-07)
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options,
            });

            BuildSummary summary = report.summary;
            Debug.Log($"[Build] {summary.result}: {summary.outputPath}, {summary.totalSize / (1024f * 1024f):F1} MB, " +
                      $"{summary.totalErrors} errors, {summary.totalWarnings} warnings, {summary.totalTime.TotalSeconds:F0} s, options {options}.");

            if (summary.result != BuildResult.Succeeded) Fail($"Build {summary.result}.");
        }

        static void Fail(string message)
        {
            Debug.LogError($"[Build] {message}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
