using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// The songs' settings (GM-31 – GM-33): the songs in the Songs panel's order, when the attract mode starts them and how
    /// they're scheduled; the lessons' cue (the breathing glow, the look-ahead, the dimming) and pacing; the songs hint; and
    /// the first-run warm-up's steps.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Demo Config", fileName = "DemoConfig")]
    public sealed class DemoConfig : ScriptableObject
    {
        [Tooltip("The songs, in the Songs panel's order (UI-13); the attract mode plays them in turn.")]
        public DemoSong[] Songs = Array.Empty<DemoSong>();
        [Tooltip("Attract mode: a song starts by itself after this long in Play without the player striking a bar (s).")]
        public float AttractIdleSeconds = 30f;
        [Tooltip("From the start (Listen or the attract mode) to the first note (s).")]
        public float LeadInSeconds = 1f;
        [Tooltip("Notes are scheduled on the DSP clock this far ahead of when they sound (s), as the looper's are.")]
        public double LookaheadSeconds = 0.12;

        [Header("Lessons (GM-32)")]
        [Tooltip("From a phrase's start (or Hear again) to its first note (s).")]
        public float PhraseLeadInSeconds = 0.6f;
        [Tooltip("The next bar's glow breathes between these (_NM_BarGlow), within XR-07.")]
        public float CueGlowMin = 0.18f;
        public float CueGlowMax = 0.55f;
        [Tooltip("Breaths per second.")]
        public float CuePulseHz = 1.1f;
        [Tooltip("How many notes after the next one also light.")]
        public int LookAhead = 2;
        [Tooltip("_NM_BarHighlight of the look-ahead bars.")]
        [Range(0f, 1f)] public float LookAheadHighlight = 0.55f;
        [Tooltip("_NM_BarHighlight of every other bar: GM-28's dimming.")]
        [Range(0f, 1f)] public float RestHighlight = 0f;
        [Tooltip("\"Well played!\": the pause after a phrase before the next one is heard (s).")]
        public float PhraseDoneSeconds = 1.2f;
        [Tooltip("The once-only notice \"Learn a song · Pause › Songs\": after this long in Play (s), shown this long (s).")]
        public float SongsHintDelaySeconds = 12f;
        public float SongsHintSeconds = 4f;

        [Header("Warm-up (GM-33)")]
        [Tooltip("\"Nice!\": the pause after a step before the next one (s).")]
        public float WarmupStepDoneSeconds = 1.0f;
        [Tooltip("Step 1: the bar to strike.")]
        public int WarmupStrikeMidi = 60;
        [Tooltip("Step 2: the five-note tune to follow.")]
        public int[] WarmupTune = { 60, 64, 67, 64, 60 };
        [Tooltip("Step 3: the bar to strike softly and then hard.")]
        public int WarmupSoftLoudMidi = 67;
        [Tooltip("Step 4: the bar to roll on, how many alternating strokes, and the longest gap between them (s).")]
        public int WarmupRollMidi = 64;
        public int WarmupRollStrikes = 6;
        public float WarmupRollGap = 0.3f;
    }
}
