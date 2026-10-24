using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// What Scenario_Selva's lightmaps were baked from (<see cref="SelvaLighting.InputsHash"/>), so the setup bakes only
    /// when something that affects them changed and a test can tell when they're stale. Editor-only.
    /// </summary>
    public sealed class SelvaLightingStamp : ScriptableObject
    {
        public string InputsHash;
    }
}
