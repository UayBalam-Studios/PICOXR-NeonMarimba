using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>Runs every existing SetupPhaseN.Run in phase order, then the features' setups (TECH-06).</summary>
    public static class SetupRunner
    {
        const int MaxPhase = 16;

        /// <summary>Features built after the phases (not numbered phases), in order.</summary>
        static readonly Action[] Features =
        {
            SetupSongs.Run,
            SetupDrums.Run,
            SetupTour.Run,
            SetupKiosco.Run,
            SetupMenuRay.Run,
            SetupLanguages.Run,
            SetupVoices.Run,
            SetupGripSlides.Run,
        };

        [MenuItem("Tools/NeonMarimba/Setup/Run All")]
        public static void RunAll()
        {
            Assembly assembly = typeof(SetupRunner).Assembly;
            for (int phase = 0; phase <= MaxPhase; phase++)
            {
                Type type = assembly.GetType($"UayBalam.NeonMarimba.Editor.Setup.SetupPhase{phase}");
                MethodInfo run = type?.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (run == null) continue;

                // Phase 2 builds the sample bank from generated clips; generate them first if any is missing.
                if (phase == 2) Audio.MarimbaSampleGenerator.GenerateIfMissing();

                // Phase 4 assigns the ambience beds; generate them first if any is missing.
                if (phase == 4) Audio.AmbienceGenerator.GenerateIfMissing();

                Debug.Log($"[Setup] Running SetupPhase{phase}");
                run.Invoke(null, null);
            }

            foreach (Action feature in Features)
            {
                Debug.Log($"[Setup] Running {feature.Method.DeclaringType?.Name}");
                feature();
            }
        }
    }
}
