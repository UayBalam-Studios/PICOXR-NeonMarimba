using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Scenario_Selva's baked lighting (PRD 5.2) through <see cref="WorldLighting"/>: SelvaConfig's lightmap density and
    /// the bake on demand. Its assets keep their Phase 10 paths (SelvaLighting.lighting, SelvaLightingStamp.asset).
    /// </summary>
    public static class SelvaLighting
    {
        public static readonly WorldLighting.Target Target = new()
        {
            Name = "Selva", ScenePath = SetupPhase7.SelvaScenePath, ConfigPath = "Assets/Config/SelvaConfig.asset",
            DefinitionPath = "Assets/Config/Scenarios/Selva.asset",
        };

        public static LightingSettings ApplySettings(Scene scene, SelvaConfig selva) =>
            WorldLighting.ApplySettings(scene, Target, selva.NearTexelsPerMeter, selva.MaxLightmapSize);

        public static string InputsHash(Scene scene) => WorldLighting.InputsHash(scene, Target);

        /// <summary>True when the open Selva scene's lighting is missing or was baked from other inputs.</summary>
        public static bool IsStale(Scene scene) => WorldLighting.IsStale(scene, Target);

        [MenuItem("Tools/NeonMarimba/Setup/Bake Selva Lighting")]
        public static void BakeMenu() => WorldLighting.Bake(Target, true);

        /// <summary>Bakes Scenario_Selva when its lighting is stale; true if it baked.</summary>
        public static bool BakeIfStale() => WorldLighting.Bake(Target, false);

        /// <summary>Batch entry (with a graphics device): bake if stale, then quit with 0, or 1 on failure.</summary>
        public static void BakeLightingBatch() => WorldLighting.BakeBatch(Target);
    }
}
