using System.Collections.Generic;
using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Wires <see cref="ComfortApplier"/> to the XRI Starter "XR Origin (XR Rig)" (structure confirmed in
    /// docs/PROGRESS.md, Phase 1). Components are found by type name so the Starter sample's namespaces don't leak in.
    /// </summary>
    static class ComfortApplierWiring
    {
        // Locomotion providers whose GameObjects are switched off (each sits on its own child of "Locomotion").
        static readonly string[] DisabledProviderTypes =
        {
            "DynamicMoveProvider", "TeleportationProvider", "GrabMoveProvider", "TwoHandedGrabMoveProvider",
            "ClimbProvider", "JumpProvider", "GravityProvider",
        };

        const string TeleportInteractorName = "Teleport Interactor";
        const string ControllerInputActionManagerType = "ControllerInputActionManager";

        public static void Wire(ComfortApplier applier, ComfortConfig comfort, XROrigin origin)
        {
            PlacementConfig placement = AssetDatabase.LoadAssetAtPath<PlacementConfig>("Assets/_Project/Config/PlacementConfig.asset");
            MonoBehaviour[] behaviours = origin.GetComponentsInChildren<MonoBehaviour>(true);

            var disabledObjects = new List<Object>();
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null) continue;

                string typeName = behaviour.GetType().Name;
                if (DisabledProviderTypes.Contains(typeName) && !disabledObjects.Contains(behaviour.gameObject))
                {
                    disabledObjects.Add(behaviour.gameObject);
                }
            }

            foreach (Transform t in origin.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == TeleportInteractorName) disabledObjects.Add(t.gameObject);
            }

            Object[] inputManagers = behaviours
                .Where(b => b != null && b.GetType().Name == ControllerInputActionManagerType)
                .Cast<Object>()
                .ToArray();

            SnapTurnProvider snapTurn = origin.GetComponentInChildren<SnapTurnProvider>(true);
            ContinuousTurnProvider continuousTurn = origin.GetComponentInChildren<ContinuousTurnProvider>(true);
            Object[] nearFar = origin.GetComponentsInChildren<NearFarInteractor>(true).Cast<Object>().ToArray();

            SetupPhase1.Wire(applier, "_comfort", comfort);
            SetupPhase1.Wire(applier, "_placement", placement);
            SetupPhase1.Wire(applier, "_cameraOffset", origin.CameraFloorOffsetObject.transform);
            SetupPhase1.Wire(applier, "_camera", origin.Camera.transform);
            SetupPhase1.Wire(applier, "_snapTurn", snapTurn);
            SetupPhase1.Wire(applier, "_continuousTurn", continuousTurn);
            SetArray(applier, "_nearFarInteractors", nearFar);
            SetArray(applier, "_disabledObjects", disabledObjects.ToArray());
            SetArray(applier, "_disabledBehaviours", inputManagers);

            Debug.Log($"[Setup] ComfortApplier: snap turn {(snapTurn != null)}, continuous turn {(continuousTurn != null)}, " +
                      $"{nearFar.Length} near-far, {disabledObjects.Count} objects off " +
                      $"({string.Join(", ", disabledObjects.Select(o => o.name))}), {inputManagers.Length} input managers off.");
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
