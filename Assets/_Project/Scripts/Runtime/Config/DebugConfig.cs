using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Development-build tunables.</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Debug Config", fileName = "DebugConfig")]
    public sealed class DebugConfig : ScriptableObject
    {
        [Tooltip("GM-17: dev builds, hold both grips this long to force a Surge (s).")]
        public float DevForceSurgeHoldSeconds = 1.0f;
    }
}
