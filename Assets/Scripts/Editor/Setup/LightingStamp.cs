using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// What a world's lightmaps were baked from (<see cref="WorldLighting.InputsHash"/>), so the setup bakes only when
    /// something that affects them changed and a test can tell when they're stale. <see cref="Formula"/> is the hash's
    /// version (<see cref="WorldLighting.Formula"/>). Editor-only.
    /// </summary>
    public sealed class LightingStamp : ScriptableObject
    {
        public string InputsHash;
        public int Formula;
    }
}
