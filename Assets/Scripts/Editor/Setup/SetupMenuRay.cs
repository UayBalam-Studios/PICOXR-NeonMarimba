using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The menu ray (UI-15, XR-13). Idempotent: in Bootstrap, every Near-Far Interactor's far caster takes into its raycast
    /// mask every layer a ray-reachable canvas is on. XRI's UI raycast (TrackedDeviceGraphicRaycaster) skips graphics on
    /// layers outside the caster's mask, and SetupTour puts the pause menu, Options, Songs and the tour card on the Menu
    /// layer. Saves only when a mask changed. The ray itself is code and config (UiRayLineGate.SetMenuRays,
    /// UIConfig.MenuRayLength).
    /// </summary>
    public static class SetupMenuRay
    {
        [MenuItem("Tools/NeonMarimba/Setup/Menu Ray")]
        public static void Run()
        {
            if (LayerMask.NameToLayer(SetupTour.MenuLayerName) < 0)
            {
                throw new InvalidOperationException("[Setup] Run SetupTour first (the Menu layer).");
            }

            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);
            int changed = IncludeUiLayers(scene);
            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"[Setup] Menu ray complete ({changed} far caster mask(s) widened).");
        }

        /// <summary>Widens every far caster's mask in <paramref name="scene"/> by the ray-reachable canvases' layers.</summary>
        static int IncludeUiLayers(Scene scene)
        {
            int layers = UiLayerMask(scene);
            int changed = 0;
            foreach (CurveInteractionCaster caster in FarCasters(scene))
            {
                int mask = caster.raycastMask.value;
                if ((mask & layers) == layers) continue;

                caster.raycastMask = mask | layers;
                EditorUtility.SetDirty(caster);
                changed++;
            }

            return changed;
        }

        /// <summary>
        /// For tests: one line per far caster in <paramref name="scene"/> that can't reach a ray-reachable canvas's layer,
        /// and one if the scene has no far caster or no such canvas. Empty when every ray reaches every menu.
        /// </summary>
        public static List<string> MissingRayLayers(Scene scene)
        {
            var problems = new List<string>();
            int layers = UiLayerMask(scene);
            if ((layers & (1 << LayerMask.NameToLayer(SetupTour.MenuLayerName))) == 0) problems.Add("No ray-reachable canvas on the Menu layer.");

            int casters = 0;
            foreach (CurveInteractionCaster caster in FarCasters(scene))
            {
                casters++;
                int missing = layers & ~caster.raycastMask.value;
                for (int layer = 0; layer < 32; layer++)
                {
                    if ((missing & (1 << layer)) != 0) problems.Add($"{caster.transform.parent?.name}/{caster.name} can't reach layer {LayerMask.LayerToName(layer)}.");
                }
            }

            if (casters == 0) problems.Add("No Near-Far Interactor far caster.");
            return problems;
        }

        /// <summary>The layers of every canvas the ray can press (it has a TrackedDeviceGraphicRaycaster).</summary>
        static int UiLayerMask(Scene scene)
        {
            int mask = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TrackedDeviceGraphicRaycaster raycaster in root.GetComponentsInChildren<TrackedDeviceGraphicRaycaster>(true))
                {
                    mask |= 1 << raycaster.gameObject.layer;
                }
            }

            return mask;
        }

        static IEnumerable<CurveInteractionCaster> FarCasters(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (NearFarInteractor interactor in root.GetComponentsInChildren<NearFarInteractor>(true))
                {
                    CurveInteractionCaster caster = interactor.farInteractionCaster as CurveInteractionCaster;
                    if (caster == null) caster = interactor.GetComponentInChildren<CurveInteractionCaster>(true);
                    if (caster == null)
                    {
                        Debug.LogWarning($"[Setup] {interactor.name} has no CurveInteractionCaster; its ray can't be widened.");
                        continue;
                    }

                    yield return caster;
                }
            }
        }
    }
}
