using System;
using System.IO;
using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Feature — Grip slides (GM-05b reworked 2026-11-24; a feature, not a numbered phase). Idempotent:
    /// - NeonInput's Play map gets GripLeftValue and GripRightValue (each grip's analog travel; the grip button alone
    ///   missed grips held lightly), added once, keeping every action's id.
    /// - In Bootstrap the InstrumentController reads Play/GripLeft and GripRight and the two values (a mallet slides only
    ///   while its grip is held), and the DebugInputRouter Play/TriggerLeft and TriggerRight (SetupPhase8 added them for
    ///   the height setup): the dev Surge shortcut moves to both grips + both triggers, since a held grip is now how a
    ///   mallet slides. The scene saves only when a reference changed.
    /// - StrikeConfig gets its new fields (DragDecay, SlideHoldDepth, GripHoldValue, GripReleaseValue, UpperRowSpaceBridge) written with
    ///   their defaults.
    /// The rest of the feature is code (StrikeDetector's grip and fading slides, PlayInputRouter's stick direction) and
    /// the setups that build the changed text (SetupPhase8's Controls row, SetupSongs' slide strip).
    /// </summary>
    public static class SetupGripSlides
    {
        const string InputActionsPath = "Assets/Input/NeonInput.inputactions";
        const string StrikeConfigPath = "Assets/Config/StrikeConfig.asset";

        [MenuItem("Tools/NeonMarimba/Setup/Grip Slides - Grips, Triggers and the Drag Decay")]
        public static void Run()
        {
            bool inputChanged = EnsureGripValueActions();

            var strike = AssetDatabase.LoadAssetAtPath<StrikeConfig>(StrikeConfigPath);
            if (strike == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 first: no StrikeConfig.");

            // A field new to the class loads with its default; writing the asset puts it in the file.
            string configText = AssetText(StrikeConfigPath);
            bool configChanged = !configText.Contains("DragDecay:") || !configText.Contains("SlideHoldDepth:") || !configText.Contains("GripHoldValue:") ||
                                 !configText.Contains("UpperRowSpaceBridge:");
            if (configChanged)
            {
                EditorUtility.SetDirty(strike);
                AssetDatabase.SaveAssets();
            }

            float decay = strike.DragDecay; // the scene open below unloads unreferenced assets
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);
            bool sceneChanged = WireBootstrap(scene);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"[Setup] Grip slides complete (DragDecay {decay}{(inputChanged ? ", grip value actions added" : "")}" +
                      $"{(configChanged ? ", StrikeConfig saved" : "")}{(sceneChanged ? ", Bootstrap wired" : "")}).");
        }

        /// <summary>Each grip's analog travel, added to the Play map once; true when the file changed.</summary>
        static bool EnsureGripValueActions()
        {
            if (!File.Exists(InputActionsPath)) throw new InvalidOperationException($"[Setup] Run SetupPhase1 first: no {InputActionsPath}.");

            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(InputActionsPath));
            try
            {
                InputActionMap play = asset.FindActionMap("Play", true);
                bool changed = false;
                if (play.FindAction("GripLeftValue") == null)
                {
                    play.AddAction("GripLeftValue", InputActionType.Value, "<XRController>{LeftHand}/grip", expectedControlLayout: "Axis");
                    changed = true;
                }

                if (play.FindAction("GripRightValue") == null)
                {
                    play.AddAction("GripRightValue", InputActionType.Value, "<XRController>{RightHand}/grip", expectedControlLayout: "Axis");
                    changed = true;
                }

                if (!changed) return false;

                File.WriteAllText(InputActionsPath, asset.ToJson());
                AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceSynchronousImport);
                return true;
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        static bool WireBootstrap(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            InstrumentController controller = roots.Select(r => r.GetComponentInChildren<InstrumentController>(true)).FirstOrDefault(c => c != null);
            if (controller == null) throw new InvalidOperationException("[Setup] Grip slides: no InstrumentController in Bootstrap; run Run All.");

            DebugInputRouter debug = roots.Select(r => r.GetComponentInChildren<DebugInputRouter>(true)).FirstOrDefault(d => d != null);
            if (debug == null) throw new InvalidOperationException("[Setup] Grip slides: no DebugInputRouter in Bootstrap; run Run All.");

            bool changed = false;
            changed |= WireIfChanged(controller, "_gripLeft", ActionReference("GripLeft"));
            changed |= WireIfChanged(controller, "_gripRight", ActionReference("GripRight"));
            changed |= WireIfChanged(controller, "_gripLeftValue", ActionReference("GripLeftValue"));
            changed |= WireIfChanged(controller, "_gripRightValue", ActionReference("GripRightValue"));
            changed |= WireIfChanged(debug, "_triggerLeft", ActionReference("TriggerLeft"));
            changed |= WireIfChanged(debug, "_triggerRight", ActionReference("TriggerRight"));
            return changed;
        }

        static bool WireIfChanged(Object target, string field, Object value)
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(field);
            if (property == null) throw new InvalidOperationException($"[Setup] {target.GetType().Name} has no serialized field '{field}'.");
            if (property.objectReferenceValue == value) return false;

            SetupUtils.Wire(target, field, value);
            return true;
        }

        static InputActionReference ActionReference(string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName);
            if (reference == null) throw new InvalidOperationException($"[Setup] No InputActionReference for '{actionName}' in {InputActionsPath}.");
            return reference;
        }

        static string AssetText(string path)
        {
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", path);
            return File.Exists(full) ? File.ReadAllText(full) : string.Empty;
        }
    }
}
