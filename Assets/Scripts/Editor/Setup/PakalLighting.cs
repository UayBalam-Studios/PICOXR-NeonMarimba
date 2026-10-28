using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Scenario_Pakal's baked lighting (PRD 5.2, GM-30) through <see cref="WorldLighting"/>: PakalConfig's lightmap density
    /// (Config/Lighting/PakalLighting.lighting) and the bake on demand (PakalLightingStamp.asset).
    /// </summary>
    public static class PakalLighting
    {
        public static readonly WorldLighting.Target Target = new()
        {
            Name = "Pakal", ScenePath = SetupPhase14.PakalScenePath, ConfigPath = SetupPhase14.PakalConfigPath,
            DefinitionPath = "Assets/Config/Scenarios/Pakal.asset",
        };

        public static LightingSettings ApplySettings(Scene scene, PakalConfig pakal) =>
            WorldLighting.ApplySettings(scene, Target, pakal.NearTexelsPerMeter, pakal.MaxLightmapSize);

        /// <summary>True when the open crypt scene's lighting is missing or was baked from other inputs.</summary>
        public static bool IsStale(Scene scene) => WorldLighting.IsStale(scene, Target);

        [MenuItem("Tools/NeonMarimba/Setup/Bake Pakal Lighting")]
        public static void BakeMenu() => WorldLighting.Bake(Target, true);

        /// <summary>Batch entry (with a graphics device): bake if stale, then quit with 0, or 1 on failure.</summary>
        public static void BakeLightingBatch() => WorldLighting.BakeBatch(Target);
    }
}
