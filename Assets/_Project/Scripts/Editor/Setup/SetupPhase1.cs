using System.IO;
using System.Linq;
using ByteDance.PICO.XR;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 1: layers, config assets, NeonInput actions, the Bootstrap rig (XRI Starter XR Origin, PXR_Manager,
    /// InstrumentAnchor + placeholder frame, services, routers, fade, pause placeholder, EventSystem) and the
    /// Synth Horizon gray box. Idempotent.
    /// </summary>
    public static class SetupPhase1
    {
        public const string ScenarioScenePath = "Assets/_Project/Scenes/Scenario_SynthHorizon.unity";
        const string ConfigFolder = "Assets/_Project/Config";
        const string ComfortConfigPath = ConfigFolder + "/ComfortConfig.asset";
        const string PerformanceConfigPath = ConfigFolder + "/PerformanceConfig.asset";
        const string PlacementConfigPath = ConfigFolder + "/PlacementConfig.asset";
        const string DebugConfigPath = ConfigFolder + "/DebugConfig.asset";
        const string InputActionsPath = "Assets/_Project/Input/NeonInput.inputactions";
        const string PlaceholderFolder = "Assets/_Project/Art/Placeholder";
        const string StarterRigFilter = "\"XR Origin (XR Rig)\" t:Prefab";
        const string UnlitShader = "Universal Render Pipeline/Unlit";

        // GM-19: circle-of-fifths order, clockwise from straight ahead.
        static readonly string[] FifthsNames = { "C", "G", "D", "A", "E", "B", "F#", "C#", "G#", "D#", "A#", "F" };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 1 - XR Foundation")]
        public static void Run()
        {
            SetupUtils.EnsureLayer("Instrument");
            SetupUtils.EnsureLayer("PokeUI");

            SetupUtils.EnsureAsset<ComfortConfig>(ComfortConfigPath);
            SetupUtils.EnsureAsset<PerformanceConfig>(PerformanceConfigPath);
            SetupUtils.EnsureAsset<PlacementConfig>(PlacementConfigPath);
            SetupUtils.EnsureAsset<DebugConfig>(DebugConfigPath);

            EnsureInputActions();
            AssetDatabase.SaveAssets();

            BuildScenarioScene();
            BuildBootstrapScene();

            SetupUtils.SetBuildScenes(SetupPhase0.BootstrapScenePath, ScenarioScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 1 complete.");
        }

        // ---------------------------------------------------------------- input

        /// <summary>Creates NeonInput.inputactions (5.4, map "Play") once; afterwards only reports missing actions.</summary>
        static void EnsureInputActions()
        {
            if (File.Exists(InputActionsPath))
            {
                InputActionAsset existing = InputActionAsset.FromJson(File.ReadAllText(InputActionsPath));
                foreach (string name in new[] { "Pause", "LeftStick", "RecenterInstrument", "ScenarioPrev", "ScenarioNext", "LooperRec", "LooperUndo", "GripLeft", "GripRight" })
                {
                    if (existing.FindAction($"Play/{name}") == null) Debug.LogError($"[Setup] {InputActionsPath} is missing Play/{name}.");
                }

                Object.DestroyImmediate(existing);
                return;
            }

            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "NeonInput";
            InputActionMap play = asset.AddActionMap("Play");
            // menuButton resolves only if the provider reports a MenuButton feature; PXR_Controller names it "menu" (5.4).
            play.AddAction("Pause", InputActionType.Button, "<XRController>{LeftHand}/menuButton")
                .AddBinding("<PXR_Controller>{LeftHand}/menu");
            play.AddAction("LeftStick", InputActionType.Value, "<XRController>{LeftHand}/primary2DAxis", expectedControlLayout: "Vector2");
            play.AddAction("RecenterInstrument", InputActionType.Button, "<XRController>{LeftHand}/primary2DAxisClick");
            play.AddAction("ScenarioPrev", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton");
            play.AddAction("ScenarioNext", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
            play.AddAction("LooperRec", InputActionType.Button, "<XRController>{RightHand}/primaryButton");
            play.AddAction("LooperUndo", InputActionType.Button, "<XRController>{LeftHand}/primaryButton");
            play.AddAction("GripLeft", InputActionType.Button, "<XRController>{LeftHand}/gripPressed");
            play.AddAction("GripRight", InputActionType.Button, "<XRController>{RightHand}/gripPressed");

            SetupUtils.EnsureFolder(Path.GetDirectoryName(InputActionsPath));
            File.WriteAllText(InputActionsPath, asset.ToJson());
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceSynchronousImport);
        }

        static InputActionReference ActionReference(string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName);
            if (reference == null) Debug.LogError($"[Setup] No InputActionReference for '{actionName}' in {InputActionsPath}.");
            return reference;
        }

        // ---------------------------------------------------------------- scenario

        static void BuildScenarioScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(ScenarioScenePath);
            RenderSettings.skybox = null;

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            SetupUtils.EnsureComponent<ScenarioRoot>(root);

            GameObject generated = SetupUtils.EnsureChild(root, "Generated");

            Material deckMat = EnsureColorMaterial("PH_DeckMat", new Color32(0x20, 0x20, 0x2A, 0xFF));
            Material groundMat = EnsureColorMaterial("PH_GroundMat", new Color32(0x0A, 0x0A, 0x10, 0xFF));
            Material markerMat = EnsureColorMaterial("PH_MarkerMat", new Color32(0x60, 0x60, 0x70, 0xFF));

            // PH_Deck: cylinder r 2.0 × 0.02 (Unity's cylinder is 1 m wide, 2 m tall), top at y = 0.
            GameObject deck = CreatePrimitive(PrimitiveType.Cylinder, "PH_Deck", generated.transform, deckMat);
            deck.transform.localPosition = new Vector3(0f, -0.01f, 0f);
            deck.transform.localScale = new Vector3(4f, 0.01f, 4f);

            // PH_Ground: 100 × 100 plane (Unity's plane is 10 × 10), just under the deck.
            GameObject ground = CreatePrimitive(PrimitiveType.Plane, "PH_Ground", generated.transform, groundMat);
            ground.transform.localPosition = new Vector3(0f, -0.03f, 0f);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);

            // 12 PH_Marker cubes (1 m) at radius 20 in circle-of-fifths order, clockwise from +Z, with note names.
            for (int i = 0; i < FifthsNames.Length; i++)
            {
                float angle = i * 30f;
                Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                Vector3 direction = rotation * Vector3.forward;

                GameObject marker = CreatePrimitive(PrimitiveType.Cube, $"PH_Marker_{FifthsNames[i]}", generated.transform, markerMat);
                marker.transform.localPosition = direction * 20f + Vector3.up * 0.5f;
                marker.transform.localRotation = rotation;

                GameObject labelGo = SetupUtils.EnsureChild(marker, $"Label_{FifthsNames[i]}");
                labelGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                labelGo.transform.localRotation = Quaternion.identity; // TMP reads along +Z: the deck looks outward along it
                TextMeshPro label = SetupUtils.EnsureComponent<TextMeshPro>(labelGo);
                label.text = FifthsNames[i];
                label.fontSize = 12f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.white;
                label.rectTransform.sizeDelta = new Vector2(4f, 2f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Returns the named child, creating it from a primitive if missing (so reruns keep object ids). Colliders are
        /// removed (no gameplay physics, 5.2) and the material is (re)applied.
        /// </summary>
        static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Material material)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(parent, false);
            }

            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static Material EnsureColorMaterial(string name, Color color)
        {
            Material material = SetupUtils.EnsureMaterial($"{PlaceholderFolder}/{name}.mat", UnlitShader);
            if (material != null && material.GetColor("_BaseColor") != color)
            {
                material.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        // ---------------------------------------------------------------- bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load the configs only now: opening a scene in Single mode unloads unreferenced assets, so objects loaded
            // earlier would be wired as null.
            var comfort = AssetDatabase.LoadAssetAtPath<ComfortConfig>(ComfortConfigPath);
            var performance = AssetDatabase.LoadAssetAtPath<PerformanceConfig>(PerformanceConfigPath);
            var placement = AssetDatabase.LoadAssetAtPath<PlacementConfig>(PlacementConfigPath);
            var debug = AssetDatabase.LoadAssetAtPath<DebugConfig>(DebugConfigPath);

            XROrigin origin = EnsureStarterRig(scene);
            if (origin == null) return;

            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            SetupUtils.EnsureComponent<PXR_Manager>(origin.gameObject);

            Camera camera = origin.Camera;
            camera.tag = "MainCamera";
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 1000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            SetupUtils.EnsureComponent<UniversalAdditionalCameraData>(camera.gameObject).renderPostProcessing = false;

            // Camera Offset/InstrumentAnchor/Instrument + PH_InstrumentFrame (GM-03, XR-01).
            GameObject cameraOffset = origin.CameraFloorOffsetObject;
            GameObject anchorGo = SetupUtils.EnsureChild(cameraOffset, "InstrumentAnchor");
            GameObject instrument = SetupUtils.EnsureChild(anchorGo, "Instrument");
            Transform[] legs = BuildPlaceholderFrame(instrument, placement);
            InstrumentAnchor anchor = SetupUtils.EnsureComponent<InstrumentAnchor>(anchorGo);
            Wire(anchor, "_config", placement);
            Wire(anchor, "_camera", camera.transform);
            Wire(anchor, "_instrument", instrument.transform);
            WireArray(anchor, "_frameLegs", legs);

            // ScreenFade: child of the Main Camera, a quad 0.3 m ahead (XR-06).
            GameObject fadeGo = SetupUtils.EnsureChild(camera.gameObject, "ScreenFade");
            fadeGo.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            fadeGo.transform.localRotation = Quaternion.identity;
            fadeGo.transform.localScale = new Vector3(1f, 1f, 1f);
            MeshFilter fadeFilter = SetupUtils.EnsureComponent<MeshFilter>(fadeGo);
            fadeFilter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            MeshRenderer fadeRenderer = SetupUtils.EnsureComponent<MeshRenderer>(fadeGo);
            fadeRenderer.sharedMaterial = EnsureFadeMaterial();
            fadeRenderer.enabled = false;
            ScreenFade fade = SetupUtils.EnsureComponent<ScreenFade>(fadeGo);
            Wire(fade, "_quad", fadeRenderer);

            // Services and routers on one root.
            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            GameBootstrap bootstrap = SetupUtils.EnsureComponent<GameBootstrap>(services);
            Wire(bootstrap, "_comfort", comfort);
            Wire(bootstrap, "_performance", performance);
            Wire(bootstrap, "_placement", placement);
            Wire(bootstrap, "_debug", debug);
            SetupUtils.EnsureComponent<SessionMonitor>(services);
            SetupUtils.EnsureComponent<RecenterService>(services);
            ComfortApplier comfortApplier = SetupUtils.EnsureComponent<ComfortApplier>(services);
            ComfortApplierWiring.Wire(comfortApplier, comfort, origin);

            PauseInputRouter pauseRouter = SetupUtils.EnsureComponent<PauseInputRouter>(services);
            Wire(pauseRouter, "_pause", ActionReference("Pause"));
            PlayInputRouter playRouter = SetupUtils.EnsureComponent<PlayInputRouter>(services);
            Wire(playRouter, "_config", placement);
            Wire(playRouter, "_leftStick", ActionReference("LeftStick"));
            Wire(playRouter, "_recenterInstrument", ActionReference("RecenterInstrument"));

            // Pause placeholder (Phase 6 replaces it).
            GameObject pauseGo = SetupUtils.EnsureRootObject(scene, "PausePlaceholder");
            GameObject pauseLabelGo = SetupUtils.EnsureChild(pauseGo, "Label");
            TextMeshPro pauseLabel = SetupUtils.EnsureComponent<TextMeshPro>(pauseLabelGo);
            pauseLabel.text = "PAUSED — press Menu to resume";
            pauseLabel.fontSize = 2f;
            pauseLabel.alignment = TextAlignmentOptions.Center;
            pauseLabel.rectTransform.sizeDelta = new Vector2(2f, 0.5f);
            pauseLabelGo.SetActive(false);
            PausePlaceholderView pauseView = SetupUtils.EnsureComponent<PausePlaceholderView>(pauseGo);
            Wire(pauseView, "_camera", camera.transform);
            Wire(pauseView, "_label", pauseLabel);

            // EventSystem with only XRUIInputModule.
            GameObject eventSystemGo = SetupUtils.EnsureRootObject(scene, "EventSystem");
            SetupUtils.EnsureComponent<EventSystem>(eventSystemGo);
            foreach (BaseInputModule module in eventSystemGo.GetComponents<BaseInputModule>())
            {
                if (!(module is XRUIInputModule)) Object.DestroyImmediate(module);
            }

            SetupUtils.EnsureComponent<XRUIInputModule>(eventSystemGo);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Removes the Phase 0 rig and cube; instantiates the Starter "XR Origin (XR Rig)" prefab once.</summary>
        static XROrigin EnsureStarterRig(Scene scene)
        {
            GameObject starterPrefab = SetupUtils.FindSingleAsset<GameObject>(StarterRigFilter);
            if (starterPrefab == null) return null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                bool isStarterInstance = PrefabUtility.GetCorrespondingObjectFromSource(root) == starterPrefab;
                if (root.name == "PH_Cube" || (root.GetComponentInChildren<XROrigin>(true) != null && !isStarterInstance))
                {
                    Debug.Log($"[Setup] Removing Phase 0 object '{root.name}'.");
                    Object.DestroyImmediate(root);
                }
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(root) == starterPrefab) return root.GetComponent<XROrigin>();
            }

            SceneManager.SetActiveScene(scene);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(starterPrefab, scene);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // XR-02
            return instance.GetComponent<XROrigin>();
        }

        /// <summary>
        /// PH_InstrumentFrame: a PlaceholderWidth × 0.02 × 0.45 box outline at y = 0 (z 0 → 0.45) plus 4 legs
        /// that InstrumentAnchor stretches down to the floor. Parts are updated in place on every run.
        /// </summary>
        static Transform[] BuildPlaceholderFrame(GameObject instrument, PlacementConfig placement)
        {
            GameObject frame = SetupUtils.EnsureChild(instrument, "PH_InstrumentFrame");

            Material frameMat = EnsureColorMaterial("PH_InstrumentFrameMat", new Color32(0xB0, 0xB0, 0xC0, 0xFF));
            float width = placement.PlaceholderWidth;
            const float depth = 0.45f;
            const float bar = 0.02f;

            CreateFramePart(frame, "Front", new Vector3(0f, 0f, 0f), new Vector3(width, bar, bar), frameMat);
            CreateFramePart(frame, "Back", new Vector3(0f, 0f, depth), new Vector3(width, bar, bar), frameMat);
            CreateFramePart(frame, "Left", new Vector3(-width * 0.5f, 0f, depth * 0.5f), new Vector3(bar, bar, depth), frameMat);
            CreateFramePart(frame, "Right", new Vector3(width * 0.5f, 0f, depth * 0.5f), new Vector3(bar, bar, depth), frameMat);

            // Legs start at 1 m; InstrumentAnchor scales them to PlayHeight once it is known.
            var legs = new Transform[4];
            int i = 0;
            foreach (float x in new[] { -width * 0.5f, width * 0.5f })
            {
                foreach (float z in new[] { 0f, depth })
                {
                    legs[i] = CreateFramePart(frame, $"Leg{i}", new Vector3(x, -0.5f, z), new Vector3(bar, 1f, bar), frameMat).transform;
                    i++;
                }
            }

            return legs;
        }

        static GameObject CreateFramePart(GameObject frame, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = CreatePrimitive(PrimitiveType.Cube, name, frame.transform, material);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.layer = LayerMask.NameToLayer("Instrument");
            return part;
        }

        static Material EnsureFadeMaterial()
        {
            Material material = SetupUtils.EnsureMaterial($"{PlaceholderFolder}/PH_Fade.mat", UnlitShader);
            if (material == null) return null;

            // URP Unlit, transparent, alpha blend, rendered on top (_Surface 1 = Transparent).
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay;
            material.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- serialized wiring

        internal static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[Setup] {target.GetType().Name} has no serialized field '{field}'.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
