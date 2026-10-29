using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// The demo song (GM-31): La Cucaracha, the traditional Mexican tune (an anonymous folk melody, in the public domain),
    /// in our own arrangement for marimba, written into Assets/Config/Demo/DemoSong.asset. C major, 4/4 at 132 bpm, about
    /// 75 s, every note within C3–C6 so it shows on the Compact range too (the octave slide may still push some out: they
    /// are heard, not shown):
    /// - intro (4 bars): the bass on 1 and 3, a dyad on 2 and 4 ("oom-pah"), C, C, F, G7;
    /// - A (8 bars): the tune over the oom-pah;
    /// - B (8 bars): our variation, arpeggios in eighths from A4 up to C6 and back, over F C G7 C, so every band sounds;
    /// - A2 (8 bars): the tune in thirds, its long notes in tremolo (six strokes a beat, the Chiapas marimba's way): the
    ///   densest part, where the Surge fills;
    /// - bridge (4 bars): a walking bass under high sparkles, then a run up into
    /// - A3 (8 bars): A2 louder, the bass doubled an octave up;
    /// - ending (2 bars): a C roll from C3 to C6, a last tremolo and the final chord.
    /// Velocities vary a little (seeded), as a player's would. Deterministic and idempotent.
    /// </summary>
    public static class DemoSongBuilder
    {
        public const string Folder = "Assets/Config/Demo";
        public const string SongPath = Folder + "/DemoSong.asset";
        public const float Bpm = 132f;
        const int Seed = 5031;

        // MIDI notes.
        const int C3 = 48, D3 = 50, E3 = 52, F3 = 53, G3 = 55, A3 = 57, B3 = 59;
        const int C4 = 60, D4 = 62, E4 = 64, F4 = 65, G4 = 67, A4 = 69, B4 = 71;
        const int C5 = 72, D5 = 74, E5 = 76, F5 = 77, G5 = 79, A5 = 81, B5 = 83, C6 = 84;

        /// <summary>The chords the accompaniment plays: bass on 1 and 3, a dyad on 2 and 4.</summary>
        enum Chord { C, F, G7 }

        /// <summary>The tune (bar 0–7 of a section, beat, note, length in beats); bar −1 holds the pickups, written into the bar
    /// before the section.</summary>
        static readonly (int Bar, float Beat, int Midi, float Beats)[] Tune =
        {
            (-1, 2.5f, G4, 0.5f), (-1, 3f, G4, 0.5f), (-1, 3.5f, G4, 0.5f),
            (0, 0f, C5, 1f), (0, 1f, E5, 1.5f), (0, 2.5f, G4, 0.5f), (0, 3f, G4, 0.5f), (0, 3.5f, G4, 0.5f),
            (1, 0f, C5, 1f), (1, 1f, E5, 2f), (1, 3f, C5, 0.5f), (1, 3.5f, C5, 0.5f),
            (2, 0f, B4, 0.5f), (2, 0.5f, B4, 0.5f), (2, 1f, A4, 0.5f), (2, 1.5f, A4, 0.5f), (2, 2f, G4, 4.5f),
            (3, 2.5f, G4, 0.5f), (3, 3f, G4, 0.5f), (3, 3.5f, G4, 0.5f),
            (4, 0f, B4, 1f), (4, 1f, D5, 1.5f), (4, 2.5f, G4, 0.5f), (4, 3f, G4, 0.5f), (4, 3.5f, G4, 0.5f),
            (5, 0f, B4, 1f), (5, 1f, D5, 2f), (5, 3f, F5, 0.5f), (5, 3.5f, F5, 0.5f),
            (6, 0f, E5, 0.5f), (6, 0.5f, E5, 0.5f), (6, 1f, D5, 0.5f), (6, 1.5f, D5, 0.5f), (6, 2f, C5, 4.5f),
        };

        /// <summary>The tune's harmony bar by bar (bar 6: G7 for two beats, then C).</summary>
        static readonly Chord[] TuneChords = { Chord.C, Chord.C, Chord.G7, Chord.G7, Chord.G7, Chord.G7, Chord.G7, Chord.C };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 16 - Build Demo Song")]
        public static DemoSong Build()
        {
            SetupUtils.EnsureFolder(Folder);
            var song = SetupUtils.EnsureAsset<DemoSong>(SongPath);
            song.Title = "La Cucaracha";
            song.Credit = "Traditional (Mexico); arranged for marimba by Uay Balam Studios";
            song.Bpm = Bpm;
            song.Notes = Arrange().ToArray();
            EditorUtility.SetDirty(song);
            AssetDatabase.SaveAssets();
            return song;
        }

        /// <summary>The arrangement's notes in time order.</summary>
        public static List<DemoNote> Arrange()
        {
            var score = new Score(Seed);

            // Intro: C C F G7, the tune's pickups at its end.
            Accompany(score, 0, Chord.C, 0.55f);
            Accompany(score, 1, Chord.C, 0.55f);
            Accompany(score, 2, Chord.F, 0.6f);
            Accompany(score, 3, Chord.G7, 0.6f);

            Section(score, 4, thirds: false, tremolo: false, melody: 0.72f, accompaniment: 0.6f);
            Variation(score, 12);
            Section(score, 20, thirds: true, tremolo: true, melody: 0.8f, accompaniment: 0.65f);
            Bridge(score, 28);
            Section(score, 32, thirds: true, tremolo: true, melody: 0.9f, accompaniment: 0.72f, doubledBass: true);
            Ending(score, 40);
            return score.Sorted();
        }

        static void Section(Score score, int first, bool thirds, bool tremolo, float melody, float accompaniment, bool doubledBass = false)
        {
            for (int bar = 0; bar < 8; bar++)
            {
                if (bar == 6)
                {
                    // "…que fumar": G7 for two beats, then home to C.
                    score.Bass(first + bar, 0f, G3, accompaniment, doubledBass);
                    score.Dyad(first + bar, 1f, B3, F4, accompaniment * 0.7f);
                    score.Bass(first + bar, 2f, C3, accompaniment, doubledBass);
                    score.Dyad(first + bar, 3f, C4, E4, accompaniment * 0.7f);
                }
                else
                {
                    Accompany(score, first + bar, TuneChords[bar], accompaniment, doubledBass);
                }
            }

            foreach ((int bar, float beat, int midi, float beats) in Tune)
            {
                int lower = ThirdBelow(midi);
                if (tremolo && beats >= 1.5f)
                {
                    score.Tremolo(first + bar, beat, beats, midi, thirds ? lower : midi, melody);
                    continue;
                }

                score.Note(first + bar, beat, midi, melody);
                if (thirds) score.Note(first + bar, beat, lower, melody * 0.8f);
            }
        }

        /// <summary>The B section: arpeggios over F C G7 C, twice, growing; a C roll to close (A2's pickups follow it).</summary>
        static void Variation(Score score, int first)
        {
            int[][] up =
            {
                new[] { A4, C5, F5, A5, C6, A5, F5, C5 },
                new[] { G4, C5, E5, G5, C6, G5, E5, C5 },
                new[] { G4, B4, D5, F5, G5, F5, D5, B4 },
            };
            Chord[] chords = { Chord.F, Chord.C, Chord.G7, Chord.C, Chord.F, Chord.C, Chord.G7, Chord.C };
            for (int bar = 0; bar < 8; bar++)
            {
                float growth = 0.55f + 0.03f * bar;
                Accompany(score, first + bar, chords[bar], 0.6f);
                if (bar == 3)
                {
                    float[] beats = { 0f, 1f, 2f };
                    int[] notes = { C5, E5, G5 };
                    for (int i = 0; i < beats.Length; i++) score.Note(first + bar, beats[i], notes[i], growth + 0.1f);
                    score.Tremolo(first + bar, 3f, 1f, C6, G5, growth + 0.1f);
                    continue;
                }

                if (bar == 7)
                {
                    int[] roll = { C4, E4, G4, C5, E5, G5 };
                    for (int i = 0; i < roll.Length; i++) score.Note(first + bar, i * 0.25f, roll[i], 0.7f);
                    continue; // A2 writes its pickups into this bar
                }

                int[] pattern = up[bar % 4 == 0 ? 0 : bar % 4 == 1 ? 1 : 2];
                bool descend = bar >= 4;
                for (int i = 0; i < 8; i++) score.Note(first + bar, i * 0.5f, pattern[descend ? 7 - i : i], growth + (i == 0 ? 0.1f : 0f));
            }
        }

        /// <summary>A walking bass under high sparkles (C F G7 G7) and a run up from G4 to G5 (A3's pickups follow it).</summary>
        static void Bridge(Score score, int first)
        {
            int[][] walk = { new[] { C3, E3, G3, A3 }, new[] { F3, A3, C4, A3 }, new[] { G3, B3, D4, F4 }, new[] { G3, D3, G3, B3 } };
            int[][] sparkle = { new[] { C6, G5, E5, G5 }, new[] { A5, F5, C5, F5 }, new[] { B5, G5, D5, F5 } };
            for (int bar = 0; bar < 4; bar++)
            {
                for (int beat = 0; beat < 4; beat++)
                {
                    score.Note(first + bar, beat, walk[bar][beat], 0.7f);
                    if (bar < 3) score.Note(first + bar, beat + 0.5f, sparkle[bar][beat], 0.55f + 0.05f * bar);
                }
            }

            int[] run = { G4, A4, B4, C5, D5, E5, F5, G5 };
            for (int i = 0; i < run.Length; i++) score.Note(first + 3, i * 0.25f, run[i], 0.6f + 0.04f * i); // A3's pickups follow
        }

        /// <summary>A C roll from C3 to C6, a tremolo on E5 over C5, and the final chord on the next bar's downbeat.</summary>
        static void Ending(Score score, int first)
        {
            int[] roll = { C3, E3, G3, C4, E4, G4, C5, E5, G5, C6 };
            for (int i = 0; i < roll.Length; i++) score.Note(first, i * 0.25f, roll[i], 0.65f + 0.03f * i);
            score.Tremolo(first, 2.5f, 1.5f, E5, C5, 0.85f);
            foreach (int midi in new[] { C3, C4, E4, G4, C5, C6 }) score.Note(first + 1, 0f, midi, 1f);
        }

        static void Accompany(Score score, int bar, Chord chord, float velocity, bool doubledBass = false)
        {
            switch (chord)
            {
                case Chord.F:
                    score.Bass(bar, 0f, F3, velocity, doubledBass);
                    score.Bass(bar, 2f, C3, velocity, doubledBass);
                    score.Dyad(bar, 1f, A3, C4, velocity * 0.7f);
                    score.Dyad(bar, 3f, A3, C4, velocity * 0.7f);
                    break;
                case Chord.G7:
                    score.Bass(bar, 0f, G3, velocity, doubledBass);
                    score.Bass(bar, 2f, D3, velocity, doubledBass);
                    score.Dyad(bar, 1f, B3, F4, velocity * 0.7f);
                    score.Dyad(bar, 3f, B3, F4, velocity * 0.7f);
                    break;
                default:
                    score.Bass(bar, 0f, C3, velocity, doubledBass);
                    score.Bass(bar, 2f, G3, velocity, doubledBass);
                    score.Dyad(bar, 1f, C4, E4, velocity * 0.7f);
                    score.Dyad(bar, 3f, C4, E4, velocity * 0.7f);
                    break;
            }
        }

        /// <summary>The diatonic third below a note of C major.</summary>
        static int ThirdBelow(int midi)
        {
            int pc = midi % 12;
            // C→A, D→B, F→D, G→E: a minor third (3 semitones); E→C, A→F, B→G: a major third (4).
            return midi - (pc == 4 || pc == 9 || pc == 11 ? 4 : 3);
        }

        /// <summary>The notes as they are written, in beats from the song's start, velocities varied a little (seeded).</summary>
        sealed class Score
        {
            const int BeatsPerBar = 4;
            const int TremoloPerBeat = 6;
            readonly List<DemoNote> _notes = new List<DemoNote>();
            readonly System.Random _random;

            public Score(int seed)
            {
                _random = new System.Random(seed);
            }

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

            /// <summary>Six strokes a beat for <paramref name="beats"/>, alternating the upper and lower note (or one note).</summary>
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

            /// <summary>In time order; where two parts strike one bar at once (an accompaniment's dyad and the tune's third), once,
            /// at the louder of the two.</summary>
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
}
