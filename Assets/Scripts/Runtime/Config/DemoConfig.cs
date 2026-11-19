using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// The songs' settings (GM-31 – GM-33): the songs in the Songs panel's order and how they're scheduled; the lessons' cue
    /// (the breathing glow, the look-ahead, the dimming) and pacing; the songs hint; and the tour's playing steps.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Demo Config", fileName = "DemoConfig")]
    public sealed class DemoConfig : ScriptableObject
    {
        /// <summary>
        /// The values' version; SetupTour moves older assets on. 2: no attract mode; the tour's first bar isn't the tune's
        /// first note, and its soft, loud and roll steps are within a beginner's reach.
        /// </summary>
        public const int CurrentVersion = 2;

        [Tooltip("Setup migration marker (CurrentVersion).")]
        public int Version;

        [Tooltip("The songs, in the Songs panel's order (UI-13). They play only from Songs › Listen (GM-31).")]
        public DemoSong[] Songs = Array.Empty<DemoSong>();
        [Tooltip("From Listen to the first note (s).")]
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

        [Header("Tour (GM-33)")]
        [Tooltip("\"Nice!\": the pause after a step before the next one (s).")]
        public float WarmupStepDoneSeconds = 1.0f;
        [Tooltip("Step 1: the bar to strike. Not the tune's first note, so the cue visibly moves on after it.")]
        public int WarmupStrikeMidi = 67;
        [Tooltip("Step 2: the five-note tune to follow.")]
        public int[] WarmupTune = { 60, 64, 67, 64, 60 };
        [Tooltip("Step 3: the bar to strike softly and then hard.")]
        public int WarmupSoftLoudMidi = 67;
        [Tooltip("Step 3: a strike this strong or weaker (velocity 0..1) is soft — a gentle tap...")]
        [Range(0f, 1f)] public float WarmupSoftMax = 0.30f;
        [Tooltip("...and this strong or stronger is loud — a firm swing, well short of the hardest.")]
        [Range(0f, 1f)] public float WarmupLoudMin = 0.50f;
        [Tooltip("Step 4: the bar to roll on, how many alternating strokes, and the longest gap between them (s).")]
        public int WarmupRollMidi = 64;
        public int WarmupRollStrikes = 4;
        public float WarmupRollGap = 0.45f;
    }
}
