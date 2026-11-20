using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// A world's fog and key light (GM-18), read from its config asset (ScenarioDefinition.World): any config that is an
    /// <see cref="IWorldLookSource"/> (SelvaConfig, PakalConfig, KioscoConfig). ReactiveGlobals keeps the active world's copy
    /// and writes _NM_Fog and _NM_KeyLight from it each frame. A world may also give an Idle fog (GM-35: the plaza's mist
    /// closes in when the player stops): the fog leans to it as Idle rises; without one, Idle leaves the fog as it is.
    /// </summary>
    public readonly struct WorldLook
    {
        /// <summary>Gamma; blended toward the palette horizon by FogHorizonBlend (GM-17).</summary>
        public readonly Color FogColor;
        public readonly float FogDensity;
        public readonly float FogHorizonBlend;
        public readonly Vector3 KeyLightPosition;
        public readonly float KeyLightIntensity;
        /// <summary>The fog at full Idle (gamma; not blended toward the horizon) and its density.</summary>
        public readonly Color IdleFogColor;
        public readonly float IdleFogDensity;

        public WorldLook(Color fogColor, float fogDensity, float fogHorizonBlend, Vector3 keyLightPosition, float keyLightIntensity)
            : this(fogColor, fogDensity, fogHorizonBlend, keyLightPosition, keyLightIntensity, fogColor, fogDensity)
        {
        }

        public WorldLook(Color fogColor, float fogDensity, float fogHorizonBlend, Vector3 keyLightPosition, float keyLightIntensity,
            Color idleFogColor, float idleFogDensity)
        {
            FogColor = fogColor;
            FogDensity = fogDensity;
            FogHorizonBlend = fogHorizonBlend;
            KeyLightPosition = keyLightPosition;
            KeyLightIntensity = keyLightIntensity;
            IdleFogColor = idleFogColor;
            IdleFogDensity = idleFogDensity;
        }

        /// <summary>True when Idle changes this world's fog.</summary>
        public bool HasIdleFog => IdleFogDensity != FogDensity || IdleFogColor != FogColor;

        /// <summary>The look in a world's config; false when the asset isn't a world config.</summary>
        public static bool TryRead(ScriptableObject world, out WorldLook look)
        {
            if (world is IWorldLookSource source)
            {
                look = source.Look;
                return true;
            }

            look = default;
            return false;
        }
    }
}
