using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>The drum kit's sounds (GM-34), in <see cref="DrumConfig.Sounds"/>' order.</summary>
    public enum DrumVoice
    {
        Kick,
        Snare,
        Rim,
        Hat,
        Shaker,
        Scrape,
        ScrapeShort,
        Conga,
    }

    /// <summary>One drum hit of a groove: its step in the pattern, its sound and how hard (0..1).</summary>
    [Serializable]
    public struct DrumHit
    {
        public int Step;
        public DrumVoice Voice;
        [Range(0f, 1f)] public float Velocity;

        public DrumHit(int step, DrumVoice voice, float velocity)
        {
            Step = step;
            Voice = voice;
            Velocity = velocity;
        }
    }

    /// <summary>
    /// A drum loop (GM-34): a pattern of <see cref="Bars"/> bars of <see cref="BeatsPerBar"/> beats, each beat split into
    /// <see cref="StepsPerBeat"/> steps, that repeats on the metronome's grid at its BPM. In 6/8 the beat is the dotted
    /// quarter (two to a bar, three eighth-note steps each). Written by the Editor's DrumGrooveBuilder from our own
    /// patterns; hits are sorted by step.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Drum Groove", fileName = "Groove")]
    public sealed class DrumGroove : ScriptableObject
    {
        [Tooltip("The console's button (UI-08).")]
        public string Title = "Groove";
        [Tooltip("Under the title: \"4/4\", \"3/4\", \"6/8\".")]
        public string Meter = "4/4";
        [Min(1)] public int BeatsPerBar = 4;
        [Min(1)] public int StepsPerBeat = 4;
        [Min(1)] public int Bars = 1;
        public DrumHit[] Hits = Array.Empty<DrumHit>();

        /// <summary>Steps in the whole pattern.</summary>
        public int StepCount => Bars * BeatsPerBar * StepsPerBeat;
    }
}
