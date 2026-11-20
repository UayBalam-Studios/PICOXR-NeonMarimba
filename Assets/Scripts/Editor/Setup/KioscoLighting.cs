using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Scenario_Kiosco's baked lighting (PRD 5.2, GM-35; the Kiosco feature, part 2) through <see cref="WorldLighting"/>:
    /// KioscoConfig's lightmap density (Config/Lighting/KioscoLighting.lighting) and the bake on demand
    /// (KioscoLightingStamp.asset).
    /// </summary>
    public static class KioscoLighting
    {
        public static readonly WorldLighting.Target Target = new()
        {
            Name = "Kiosco", ScenePath = SetupKiosco.KioscoScenePath, ConfigPath = SetupKiosco.KioscoConfigPath,
            DefinitionPath = "Assets/Config/Scenarios/Kiosco.asset",
        };

        public static LightingSettings ApplySettings(Scene scene, KioscoConfig kiosco) =>
            WorldLighting.ApplySettings(scene, Target, kiosco.NearTexelsPerMeter, kiosco.MaxLightmapSize);

        /// <summary>True when the open plaza scene's lighting is missing or was baked from other inputs.</summary>
        public static bool IsStale(Scene scene) => WorldLighting.IsStale(scene, Target);

        [MenuItem("Tools/NeonMarimba/Setup/Bake Kiosco Lighting")]
        public static void BakeMenu() => WorldLighting.Bake(Target, true);

        /// <summary>Batch entry (with a graphics device): bake if stale, then quit with 0, or 1 on failure.</summary>
        public static void BakeLightingBatch() => WorldLighting.BakeBatch(Target);
    }
}
