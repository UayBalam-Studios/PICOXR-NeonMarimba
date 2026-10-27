using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Looper tunables (GM-26, GM-27): the loop-note scales the reactive engine and the bar glow use (GM-11, GM-13,
    /// GM-16), the metronome's BPM range, and the looper's limits and timing (Phase 11).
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
        [Tooltip("Beats per bar (4/4): beat 1 of each bar is the accent, and loops snap to whole bars.")]
        public int BeatsPerBar = 4;

        [Header("Looper (GM-26)")]
        [Tooltip("A loop is at least this long (s).")]
        public float MinLoopSeconds = 1f;
        [Tooltip("A loop is at most this long: recording closes on its own here (s).")]
        public float MaxLoopSeconds = 32f;
        [Tooltip("Layers, the first recording included.")]
        public int MaxLayers = 4;
        [Tooltip("Events per layer; strikes past it are dropped.")]
        public int MaxEventsPerLayer = 512;
        [Tooltip("Loop notes and metronome clicks are scheduled on the DSP clock this far ahead (s).")]
        public float LookaheadSeconds = 0.06f;
        [Tooltip("Holding CLEAR (or X) this long empties the loop (s).")]
        public float ClearHoldSeconds = 1f;
    }
}
