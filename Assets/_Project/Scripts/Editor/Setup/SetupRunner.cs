using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>Runs every existing SetupPhaseN.Run in phase order (TECH-06).</summary>
    public static class SetupRunner
    {
        const int MaxPhase = 9;

        [MenuItem("Tools/NeonMarimba/Setup/Run All")]
        public static void RunAll()
        {
            Assembly assembly = typeof(SetupRunner).Assembly;
            for (int phase = 0; phase <= MaxPhase; phase++)
            {
                Type type = assembly.GetType($"UayBalam.NeonMarimba.Editor.Setup.SetupPhase{phase}");
                MethodInfo run = type?.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (run == null) continue;

                Debug.Log($"[Setup] Running SetupPhase{phase}");
                run.Invoke(null, null);
            }
        }
    }
}
