using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Looper tunables (GM-26, GM-27). Phase 3 adds only the loop-note scales the reactive engine and the bar glow
    /// already use (GM-11, GM-13, GM-16); the looper itself arrives in Phase 7.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Looper Config", fileName = "LooperConfig")]
    public sealed class LooperConfig : ScriptableObject
    {
        [Tooltip("Loop notes feed the reactive state and ripples at this scale (GM-13, GM-16).")]
        public float LoopReactiveScale = 0.6f;

        [Tooltip("Loop notes light the bars at this scale (GM-11).")]
        public float LoopVisualScale = 0.6f;

        [Header("Metronome (GM-27; the saved BpmLast starts here)")]
        public int BpmDefault = 100;
        public int BpmMin = 50;
        public int BpmMax = 200;
        public int BpmStep = 5;
    }
}
