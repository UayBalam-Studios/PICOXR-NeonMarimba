using System.IO;
using System.Linq;
using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The XR rig: layers, the comfort, performance, placement and debug configs, the NeonInput actions, and the Bootstrap
    /// scene with the XRI Starter XR Origin (PXR_Manager, head-tracked camera), the InstrumentAnchor, the services and
    /// routers, the screen fade and the EventSystem. The instrument is built by <see cref="SetupInstrument"/>. Idempotent.
    /// </summary>
    public static class SetupXrRig
    {
        const string ConfigFolder = "Assets/Config";
        const string ComfortConfigPath = ConfigFolder + "/ComfortConfig.asset";
        const string PerformanceConfigPath = ConfigFolder + "/PerformanceConfig.asset";
        const string PlacementConfigPath = ConfigFolder + "/PlacementConfig.asset";
        const string DebugConfigPath = ConfigFolder + "/DebugConfig.asset";
        const string InputActionsPath = SetupUtils.InputActionsPath;
        const string FadeMaterialPath = "Assets/Art/Materials/ScreenFade.mat";
        const string StarterRigFilter = "\"XR Origin (XR Rig)\" t:Prefab";
        const string UnlitShader = "Universal Render Pipeline/Unlit";
        const string HmdPositionPath = "<XRHMD>/centerEyePosition";
        const string HmdRotationPath = "<XRHMD>/centerEyeRotation";

        [MenuItem("Tools/NeonMarimba/Setup/XR Rig")]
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

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] XR rig complete.");
        }

        // ---------------------------------------------------------------- input

        /// <summary>Every action of NeonInput's Play map.</summary>
        static readonly string[] ActionNames =
        {
            "Pause", "LeftStick", "RecenterInstrument", "ScenarioPrev", "ScenarioNext", "LooperRec", "LooperUndo", "GripLeft",
            "GripRight", "TriggerLeft", "TriggerRight", "GripLeftValue", "GripRightValue",
        };

        /// <summary>Creates NeonInput.inputactions (5.4, map "Play") if missing; otherwise only reports missing actions.</summary>
        static void EnsureInputActions()
        {
            if (File.Exists(InputActionsPath))
            {
                InputActionAsset existing = InputActionAsset.FromJson(File.ReadAllText(InputActionsPath));
                foreach (string name in ActionNames)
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
            // UI-03 places the marimba with either trigger.
            play.AddAction("TriggerLeft", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
            play.AddAction("TriggerRight", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            // GM-05b: each grip's analog travel (the grip button alone misses grips held lightly).
            play.AddAction("GripLeftValue", InputActionType.Value, "<XRController>{LeftHand}/grip", expectedControlLayout: "Axis");
            play.AddAction("GripRightValue", InputActionType.Value, "<XRController>{RightHand}/grip", expectedControlLayout: "Axis");

            SetupUtils.EnsureFolder(Path.GetDirectoryName(InputActionsPath));
            File.WriteAllText(InputActionsPath, asset.ToJson());
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceSynchronousImport);
        }

        static InputActionReference ActionReference(string actionName) => SetupUtils.ActionReference(actionName);

        // ---------------------------------------------------------------- bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);

            // Load the configs only now: opening a scene in Single mode unloads unreferenced assets, so objects loaded
            // earlier would be wired as null.
            var comfort = AssetDatabase.LoadAssetAtPath<ComfortConfig>(ComfortConfigPath);
            var performance = AssetDatabase.LoadAssetAtPath<PerformanceConfig>(PerformanceConfigPath);
            var placement = AssetDatabase.LoadAssetAtPath<PlacementConfig>(PlacementConfigPath);
            var debug = AssetDatabase.LoadAssetAtPath<DebugConfig>(DebugConfigPath);

            // PICO Project Validation requires exactly one XR Origin holding the only MainCamera, with PXR_Manager on its
            // root (XR-01).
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
            SetupUtils.EnsureComponent<AudioListener>(camera.gameObject);
            SetupUtils.EnsureComponent<UniversalAdditionalCameraData>(camera.gameObject).renderPostProcessing = false;
            EnsureHeadTracking(camera);

            // Camera Offset/InstrumentAnchor/Instrument (GM-03, XR-01).
            GameObject cameraOffset = origin.CameraFloorOffsetObject;
            GameObject anchorGo = SetupUtils.EnsureChild(cameraOffset, "InstrumentAnchor");
            GameObject instrument = SetupUtils.EnsureChild(anchorGo, "Instrument");
            InstrumentAnchor anchor = SetupUtils.EnsureComponent<InstrumentAnchor>(anchorGo);
            Wire(anchor, "_config", placement);
            Wire(anchor, "_camera", camera.transform);
            Wire(anchor, "_instrument", instrument.transform);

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

        /// <summary>The Starter Assets' "XR Origin (XR Rig)" prefab, instantiated once at the origin (XR-02).</summary>
        static XROrigin EnsureStarterRig(Scene scene)
        {
            GameObject starterPrefab = SetupUtils.FindSingleAsset<GameObject>(StarterRigFilter);
            if (starterPrefab == null) return null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(root) == starterPrefab) return root.GetComponent<XROrigin>();
            }

            SceneManager.SetActiveScene(scene);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(starterPrefab, scene);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return instance.GetComponent<XROrigin>();
        }

        /// <summary>The camera's TrackedPoseDriver follows the HMD's position and rotation.</summary>
        static void EnsureHeadTracking(Camera camera)
        {
            TrackedPoseDriver poseDriver = SetupUtils.EnsureComponent<TrackedPoseDriver>(camera.gameObject);
            poseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            // XRI binds these already; only replace an action whose binding is missing, so reruns keep action ids.
            if (!HasBinding(poseDriver.positionInput, HmdPositionPath))
            {
                poseDriver.positionInput = new InputActionProperty(
                    new InputAction("Position", InputActionType.Value, HmdPositionPath, expectedControlType: "Vector3"));
            }

            if (!HasBinding(poseDriver.rotationInput, HmdRotationPath))
            {
                poseDriver.rotationInput = new InputActionProperty(
                    new InputAction("Rotation", InputActionType.Value, HmdRotationPath, expectedControlType: "Quaternion"));
            }
        }

        static bool HasBinding(InputActionProperty property, string path)
        {
            InputAction action = property.action;
            if (action == null) return false;
            return action.bindings.Any(binding => binding.path == path);
        }

        static Material EnsureFadeMaterial()
        {
            Material material = SetupUtils.EnsureMaterial(FadeMaterialPath, UnlitShader);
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

        internal static void Wire(Object target, string field, Object value) => SetupUtils.Wire(target, field, value);
    }
}
