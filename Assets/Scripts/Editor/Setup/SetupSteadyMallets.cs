using System;
using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Feature — Steady mallets and a gap between the rows (GM-11, GM-02; a feature, not a numbered phase). Idempotent:
    /// - InstrumentConfig.AccidentalRaise still at its old 0.022 (a 2 mm gap under the accidentals) takes the new default
    ///   (0.030, a 1 cm gap); a value tuned to anything else stays.
    /// - StrikeConfig is written with the new VisualClampMaxSlide (its default, unless already tuned).
    /// Saves the assets only when one changed. The rest of the feature is code (MalletVisualSolver.Solve, MalletRig's
    /// visual lift).
    /// </summary>
    public static class SetupSteadyMallets
    {
        const string InstrumentConfigPath = "Assets/Config/InstrumentConfig.asset";
        const string StrikeConfigPath = "Assets/Config/StrikeConfig.asset";
        const float OldAccidentalRaise = 0.022f;

        [MenuItem("Tools/NeonMarimba/Setup/Steady Mallets - Level Clamp and the Row Gap")]
        public static void Run()
        {
            var instrument = AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath);
            var strike = AssetDatabase.LoadAssetAtPath<StrikeConfig>(StrikeConfigPath);
            if (instrument == null || strike == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 first: no InstrumentConfig or StrikeConfig.");

            bool changed = false;
            if (Mathf.Approximately(instrument.AccidentalRaise, OldAccidentalRaise))
            {
                var defaults = ScriptableObject.CreateInstance<InstrumentConfig>();
                instrument.AccidentalRaise = defaults.AccidentalRaise;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(instrument);
                changed = true;
            }

            // A field new to the class loads with its default; writing the asset puts it in the file.
            if (!AssetText(StrikeConfigPath).Contains("VisualClampMaxSlide:"))
            {
                EditorUtility.SetDirty(strike);
                changed = true;
            }

            if (changed) AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Steady mallets complete (AccidentalRaise {instrument.AccidentalRaise:0.000} m, VisualClampMaxSlide {strike.VisualClampMaxSlide:0.000} m{(changed ? ", saved" : "")}).");
        }

        static string AssetText(string path)
        {
            string full = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath) ?? ".", path);
            return System.IO.File.Exists(full) ? System.IO.File.ReadAllText(full) : string.Empty;
        }
    }
}
