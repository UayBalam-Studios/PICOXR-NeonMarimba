using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 6: menus, options, practice aids and persistence. The panels themselves are built by Phase 8 (the V2
    /// interface), which replaced the Phase 6 layouts.
    /// - Generates the UI sprites, the label atlas and PH_UiPress if they're missing, and the UITheme (Phase 8's).
    /// - Saves the configs with their new fields.
    /// - In Bootstrap: adds the label renderer to the instrument and the PersistenceDriver to GameServices; wires
    ///   GameBootstrap's XR Origin; gives UI the UiPress source, UiButtonFeedback and UiRayLineGate; removes the Phase 1/4
    ///   placeholders. Idempotent.
    /// </summary>
    public static class SetupPhase6
    {
        public const string PrefabFolder = "Assets/Prefabs/UI";

        const string ConfigFolder = "Assets/Config";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string LabelsMaterialPath = ScenarioSetupUtils.PlaceholderFolder + "/PH_BarLabelsMat.mat";

        static readonly string[] ConfigsWithNewFields =
        {
            "InstrumentConfig", "StrikeConfig", "PlacementConfig", "LooperConfig", "PerformanceConfig",
        };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 6 - Menus & Persistence")]
        public static void Run()
        {
            UiSpriteGenerator.GenerateIfMissing();
            UiFontBuilder.BuildIfMissing();
            LabelAtlasBaker.BakeIfMissing();
            UiSoundGenerator.GenerateIfMissing();

            SaveConfigs();
            UITheme theme = SetupPhase8.EnsureTheme();
            EnsureLabelsMaterial(theme);
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 6 complete.");
        }

        // ---------------------------------------------------------------- assets

        /// <summary>Writes the configs that gained fields this phase.</summary>
        static void SaveConfigs()
        {
            foreach (string name in ConfigsWithNewFields)
            {
                ScriptableObject config = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{ConfigFolder}/{name}.asset");
                if (config != null) EditorUtility.SetDirty(config);
            }

            SetupUtils.EnsureAsset<UIConfig>(UIConfigPath);
        }

        static void EnsureLabelsMaterial(UITheme theme)
        {
            Material material = SetupUtils.EnsureMaterial(LabelsMaterialPath, "NeonMarimba/NM_BarLabels");
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(LabelAtlasBaker.AtlasPath);
            if (material.GetTexture("_MainTex") != atlas)
            {
                material.SetTexture("_MainTex", atlas);
                EditorUtility.SetDirty(material);
            }

            ScenarioSetupUtils.SetColor(material, "_Tint", theme.Ink);
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "PausePlaceholder" || root.name == "TitleCard")
                {
                    Debug.Log($"[Setup] Removing placeholder '{root.name}'.");
                    Object.DestroyImmediate(root);
                }
            }

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            InstrumentView instrumentView = origin.GetComponentInChildren<InstrumentView>(true);

            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            SetupUtils.Wire(services.GetComponent<GameBootstrap>(), "_origin", origin);
            SetupUtils.EnsureComponent<PersistenceDriver>(services);

            BuildLabels(instrumentView);

            // UI press feedback: a 2D source that keeps playing while the game is paused.
            GameObject uiRoot = SetupUtils.EnsureRootObject(scene, "UI");
            AudioSource source = SetupUtils.EnsureComponent<AudioSource>(uiRoot);
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.reverbZoneMix = 0f;
            source.ignoreListenerPause = true;
            UiButtonFeedback buttonFeedback = SetupUtils.EnsureComponent<UiButtonFeedback>(uiRoot);
            SetupUtils.Wire(buttonFeedback, "_source", source);
            SetupUtils.Wire(buttonFeedback, "_press", AssetDatabase.LoadAssetAtPath<AudioClip>(UiSoundGenerator.UiPressPath));
            SetupUtils.Wire(buttonFeedback, "_feedback", feedback);

            BuildRayLineGate(uiRoot, origin);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The note labels (GM-28): a mesh renderer beside the bars, in instrument space, with NM_BarLabels.</summary>
        static void BuildLabels(InstrumentView view)
        {
            var bars = (MeshFilter)new SerializedObject(view).FindProperty("_bars").objectReferenceValue;
            GameObject labels = SetupUtils.EnsureChild(bars.transform.parent.gameObject, "Labels");
            labels.layer = bars.gameObject.layer;
            labels.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            labels.transform.localScale = Vector3.one;
            MeshFilter filter = SetupUtils.EnsureComponent<MeshFilter>(labels);
            SetupUtils.ConfigureUnlitRenderer(SetupUtils.EnsureComponent<MeshRenderer>(labels), AssetDatabase.LoadAssetAtPath<Material>(LabelsMaterialPath));
            SetupUtils.Wire(view, "_labels", filter);
        }

        /// <summary>XR-13: each Near-Far Interactor's line shows only while it points at UI.</summary>
        static void BuildRayLineGate(GameObject uiRoot, XROrigin origin)
        {
            var interactors = new System.Collections.Generic.List<Object>();
            var visuals = new System.Collections.Generic.List<Object>();
            var lines = new System.Collections.Generic.List<Object>();
            foreach (NearFarInteractor interactor in origin.GetComponentsInChildren<NearFarInteractor>(true))
            {
                CurveVisualController visual = interactor.GetComponentInChildren<CurveVisualController>(true);
                LineRenderer line = visual != null ? visual.GetComponent<LineRenderer>() : null;
                if (line == null)
                {
                    Debug.LogWarning($"[Setup] {interactor.name} has no CurveVisualController line; its ray line isn't gated.");
                    continue;
                }

                interactors.Add(interactor);
                visuals.Add(visual);
                lines.Add(line);
            }

            UiRayLineGate gate = SetupUtils.EnsureComponent<UiRayLineGate>(uiRoot);
            ScenarioSetupUtils.WireArray(gate, "_interactors", interactors.ToArray());
            ScenarioSetupUtils.WireArray(gate, "_visuals", visuals.ToArray());
            ScenarioSetupUtils.WireArray(gate, "_lines", lines.ToArray());
        }
    }
}
