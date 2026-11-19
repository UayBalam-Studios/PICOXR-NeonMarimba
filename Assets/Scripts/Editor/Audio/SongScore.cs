using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// The notes of an arrangement as they are written (GM-31): in beats from the song's start (bar × BeatsPerBar + beat),
    /// velocities varied a little (seeded), as a player's would be. Deterministic for a seed and call order.
    /// </summary>
    public sealed class SongScore
    {
        readonly List<DemoNote> _notes = new List<DemoNote>();
        readonly System.Random _random;

        /// <param name="beatsPerBar">4 in 4/4, 3 in 3/4, 2 in 6/8 (a beat is a dotted quarter there).</param>
        /// <param name="tremoloPerBeat">A tremolo's strokes per beat (about 11–13 a second at the song's tempo).</param>
        public SongScore(int seed, float beatsPerBar, int tremoloPerBeat)
        {
            _random = new System.Random(seed);
            BeatsPerBar = beatsPerBar;
            TremoloPerBeat = tremoloPerBeat;
        }

        public float BeatsPerBar { get; }

        public int TremoloPerBeat { get; }

        public void Note(int bar, float beat, int midi, float velocity)
        {
            float varied = velocity * (0.94f + 0.12f * (float)_random.NextDouble());
            _notes.Add(new DemoNote(bar * BeatsPerBar + beat, midi, Mathf.Clamp(varied, 0.05f, 1f)));
        }

        public void Bass(int bar, float beat, int midi, float velocity, bool doubled)
        {
            Note(bar, beat, midi, velocity);
            if (doubled) Note(bar, beat, midi + 12, velocity * 0.8f);
        }

        public void Dyad(int bar, float beat, int low, int high, float velocity)
        {
            Note(bar, beat, low, velocity);
            Note(bar, beat, high, velocity);
        }

        /// <summary>TremoloPerBeat strokes a beat for <paramref name="beats"/>, alternating the upper and lower note (or one note).</summary>
        public void Tremolo(int bar, float beat, float beats, int upper, int lower, float velocity)
        {
            int strokes = Mathf.RoundToInt(beats * TremoloPerBeat);
            for (int i = 0; i < strokes; i++)
            {
                bool up = i % 2 == 0;
                float accent = i == 0 ? 1f : 0.72f;
                Note(bar, beat + i / (float)TremoloPerBeat, up ? upper : lower, velocity * accent);
            }
        }

        /// <summary>
        /// In time order; where two parts strike one bar at once (an accompaniment's dyad and the tune's third), once, at
        /// the louder of the two.
        /// </summary>
        public List<DemoNote> Sorted()
        {
            var sorted = new List<DemoNote>(_notes);
            sorted.Sort((a, b) => a.Beat != b.Beat ? a.Beat.CompareTo(b.Beat) : a.Midi.CompareTo(b.Midi));
            var merged = new List<DemoNote>(sorted.Count);
            foreach (DemoNote note in sorted)
            {
                int last = merged.Count - 1;
                if (last >= 0 && Mathf.Approximately(merged[last].Beat, note.Beat) && merged[last].Midi == note.Midi)
                {
                    if (note.Velocity > merged[last].Velocity) merged[last] = note;
                    continue;
                }

                merged.Add(note);
            }

            return merged;
        }
    }
}
