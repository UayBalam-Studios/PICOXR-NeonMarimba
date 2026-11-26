using System;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>Runs every setup in order, each idempotent (TECH-06): the project, the rig and the instrument first, the worlds and the features that build on them after.</summary>
    public static class SetupRunner
    {
        /// <summary>The setups, in the order they build on each other.</summary>
        static readonly Action[] Setups =
        {
            SetupProject.Run,
            SetupXrRig.Run,
            SetupInstrument.Run,
            SetupReactive.Run,
            SetupScenarios.Run,
            SetupInterface.Run,
            SetupMarimbaKit.Run,
            SetupSelva.Run,
            SetupLooper.Run,
            SetupPerformance.Run,
            SetupPakal.Run,
            SetupSongs.Run,
            SetupDrums.Run,
            SetupTour.Run,
            SetupKiosco.Run,
            SetupMenuRay.Run,
            SetupLanguages.Run,
        };

        [MenuItem("Tools/NeonMarimba/Setup/Run All")]
        public static void RunAll()
        {
            foreach (Action setup in Setups)
            {
                Debug.Log($"[Setup] Running {setup.Method.DeclaringType?.Name}");
                setup();
            }
        }
    }
}
