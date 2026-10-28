using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// A world's fog and key light (GM-18), read from its config asset (ScenarioDefinition.World): SelvaConfig or
    /// PakalConfig. ReactiveGlobals keeps the active world's copy and writes _NM_Fog and _NM_KeyLight from it each frame.
    /// </summary>
    public readonly struct WorldLook
    {
        /// <summary>Gamma; blended toward the palette horizon by FogHorizonBlend (GM-17).</summary>
        public readonly Color FogColor;
        public readonly float FogDensity;
        public readonly float FogHorizonBlend;
        public readonly Vector3 KeyLightPosition;
        public readonly float KeyLightIntensity;

        public WorldLook(Color fogColor, float fogDensity, float fogHorizonBlend, Vector3 keyLightPosition, float keyLightIntensity)
        {
            FogColor = fogColor;
            FogDensity = fogDensity;
            FogHorizonBlend = fogHorizonBlend;
            KeyLightPosition = keyLightPosition;
            KeyLightIntensity = keyLightIntensity;
        }

        /// <summary>The look in a world's config; false when the asset isn't a world config.</summary>
        public static bool TryRead(ScriptableObject world, out WorldLook look)
        {
            switch (world)
            {
                case SelvaConfig selva:
                    look = new WorldLook(selva.FogColor, selva.FogDensity, selva.FogHorizonBlend, selva.KeyLightPosition, selva.KeyLightIntensity);
                    return true;
                case PakalConfig pakal:
                    look = new WorldLook(pakal.FogColor, pakal.FogDensity, pakal.FogHorizonBlend, pakal.KeyLightPosition, pakal.KeyLightIntensity);
                    return true;
                default:
                    look = default;
                    return false;
            }
        }
    }
}
