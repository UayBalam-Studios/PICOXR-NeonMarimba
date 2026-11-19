using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Sobre las Olas (GM-31): Juventino Rosas's waltz of 1888 (he died in 1894; the melody is in the public domain), its
    /// first two themes read from a community transcription (John Chambers's ABC in G, trillian.mit.edu) and moved to C; in
    /// our own arrangement for marimba. 3/4 at 168 bpm, about 75 s:
    /// - vamp (4 bars): oom-pah-pah on C, growing;
    /// - A (16 bars): the theme over oom-pah-pah (the bass on 1, a dyad on 2 and 3);
    /// - A2 (16 bars): A in thirds, its long notes in tremolo;
    /// - B (16 bars): the second theme;
    /// - A3 (16 bars): A again louder, with the tune an octave below too;
    /// - ending (2 bars): a C roll from C3 to C6 and the final chord.
    /// Lesson: theme A, in four phrases of four bars.
    /// </summary>
    public sealed class SobreLasOlasArrangement : SongArrangement
    {
        const int Seed = 1888;

        enum Chord { C, F, Dm, G7, A7 }

        /// <summary>Theme A (bar 0–15, beat, note, length in beats).</summary>
        static readonly (int Bar, float Beat, int Midi, float Beats)[] ThemeA =
        {
            (0, 0f, E4, 1.5f), (0, 1.5f, Ds4, 0.5f), (0, 2f, E4, 0.5f), (0, 2.5f, G4, 0.5f),
            (1, 0f, C5, 2f), (1, 2f, B4, 0.5f), (1, 2.5f, C5, 0.5f),
            (2, 0f, D5, 0.5f), (2, 0.5f, C5, 0.5f), (2, 1f, B4, 0.5f), (2, 1.5f, C5, 0.5f), (2, 2f, E4, 0.5f), (2, 2.5f, G4, 0.5f),
            (3, 0f, B4, 1.5f),
            (4, 0f, F4, 1.5f), (4, 1.5f, E4, 0.5f), (4, 2f, F4, 0.5f), (4, 2.5f, G4, 0.5f),
            (5, 0f, B4, 2f), (5, 2f, As4, 0.5f), (5, 2.5f, B4, 0.5f),
            (6, 0f, C5, 0.5f), (6, 0.5f, B4, 0.5f), (6, 1f, As4, 0.5f), (6, 1.5f, B4, 0.5f), (6, 2f, F4, 0.5f), (6, 2.5f, B4, 0.5f),
            (7, 0f, E4, 1.5f),
            (8, 0f, E4, 1.5f), (8, 1.5f, Ds4, 0.5f), (8, 2f, E4, 0.5f), (8, 2.5f, G4, 0.5f),
            (9, 0f, C5, 2f), (9, 2f, B4, 0.5f), (9, 2.5f, C5, 0.5f),
            (10, 0f, D5, 0.5f), (10, 0.5f, C5, 0.5f), (10, 1f, B4, 0.5f), (10, 1.5f, C5, 0.5f), (10, 2f, E4, 0.5f), (10, 2.5f, G4, 0.5f),
            (11, 0f, A4, 1.5f),
            (12, 0f, A4, 1.5f), (12, 1.5f, D5, 0.5f), (12, 2f, F5, 0.5f), (12, 2.5f, A5, 0.5f),
            (13, 0f, G5, 2f), (13, 2f, F5, 0.5f), (13, 2.5f, E5, 0.5f),
            (14, 0f, D5, 0.5f), (14, 0.5f, C5, 0.5f), (14, 1f, B4, 0.5f), (14, 1.5f, A4, 0.5f), (14, 2f, B4, 0.5f), (14, 2.5f, D5, 0.5f),
            (15, 0f, C5, 1.5f),
        };

        /// <summary>Theme B (bar 0–15); bar −1 holds its pickup.</summary>
        static readonly (int Bar, float Beat, int Midi, float Beats)[] ThemeB =
        {
            (-1, 2.5f, E5, 0.5f),
            (0, 0f, E5, 0.5f), (0, 0.5f, Ds5, 0.5f), (0, 1f, E5, 0.5f), (0, 1.5f, C6, 0.5f), (0, 2f, B5, 0.75f), (0, 2.75f, A5, 0.25f),
            (1, 0f, C6, 2f), (1, 2f, B5, 0.5f), (1, 2.5f, A5, 0.5f),
            (2, 0f, E5, 0.5f), (2, 0.5f, Ds5, 0.5f), (2, 1f, E5, 0.5f), (2, 1.5f, A5, 0.5f), (2, 2f, G5, 0.75f), (2, 2.75f, F5, 0.25f),
            (3, 0f, B4, 1.5f),
            (4, 0f, B4, 0.5f), (4, 0.5f, As4, 0.5f), (4, 1f, B4, 0.5f), (4, 1.5f, A5, 0.5f), (4, 2f, G5, 0.75f), (4, 2.75f, Fs5, 0.25f),
            (5, 0f, A5, 2f), (5, 2f, G5, 0.5f), (5, 2.5f, F5, 0.5f),
            (6, 0f, B4, 0.5f), (6, 0.5f, As4, 0.5f), (6, 1f, B4, 0.5f), (6, 1.5f, F5, 0.5f), (6, 2f, E5, 0.5f), (6, 2.5f, D5, 0.5f),
            (7, 0f, C5, 1.5f), (7, 2.5f, E5, 0.5f),
            (8, 0f, E5, 0.5f), (8, 0.5f, Ds5, 0.5f), (8, 1f, E5, 0.5f), (8, 1.5f, C6, 0.5f), (8, 2f, B5, 0.75f), (8, 2.75f, A5, 0.25f),
            (9, 0f, C6, 2f), (9, 2f, B5, 0.5f), (9, 2.5f, A5, 0.5f),
            (10, 0f, E5, 0.5f), (10, 0.5f, Ds5, 0.5f), (10, 1f, E5, 0.5f), (10, 1.5f, A5, 0.5f), (10, 2f, G5, 0.75f), (10, 2.75f, F5, 0.25f),
            (11, 0f, A4, 1.5f),
            (12, 0f, A4, 0.5f), (12, 0.5f, Gs4, 0.5f), (12, 1f, A4, 0.5f), (12, 1.5f, F5, 0.5f), (12, 2f, E5, 0.5f), (12, 2.5f, D5, 0.5f),
            (13, 0f, C5, 2f), (13, 2f, B4, 0.5f), (13, 2.5f, As4, 0.5f),
            (14, 0f, B4, 0.5f), (14, 0.5f, D5, 0.5f), (14, 1f, F5, 0.5f), (14, 1.5f, A5, 1f), (14, 2.5f, G5, 0.5f),
            (15, 0f, C5, 1.5f),
        };

        static readonly Chord[] HarmonyA =
        {
            Chord.C, Chord.C, Chord.C, Chord.G7, Chord.Dm, Chord.G7, Chord.G7, Chord.C,
            Chord.C, Chord.C, Chord.C, Chord.F, Chord.Dm, Chord.C, Chord.G7, Chord.C,
        };

        static readonly Chord[] HarmonyB =
        {
            Chord.C, Chord.C, Chord.C, Chord.G7, Chord.G7, Chord.G7, Chord.G7, Chord.C,
            Chord.C, Chord.C, Chord.A7, Chord.Dm, Chord.Dm, Chord.C, Chord.G7, Chord.C,
        };

        static readonly int[] PhraseStarts = { 0, 14, 28, 42 };

        public override string AssetName => "SobreLasOlas";
        public override string Title => "Sobre las Olas";
        public override string Credit => "Juventino Rosas (1888); arranged for marimba by Uay Balam Studios";
        public override string Line => "Juventino Rosas · 1888 · Waltz";
        public override SongLevel Level => SongLevel.Medium;
        public override string Meter => "3/4";
        public override float Bpm => 168f;
        public override float LessonBpm => 132f;
        public override float BeatsPerBar => 3f;
        public override float IntroBeats => 4 * 3f;

        public override void Melody(List<DemoNote> melody, List<int> phraseStarts)
        {
            AddTune(melody, ThemeA, 0);
            phraseStarts.AddRange(PhraseStarts);
        }

        public override List<DemoNote> Arrange()
        {
            var score = new SongScore(Seed, BeatsPerBar, 4);
            for (int bar = 0; bar < 4; bar++) Accompany(score, bar, Chord.C, 0.5f + 0.04f * bar, false);

            Theme(score, ThemeA, HarmonyA, 4, thirds: false, tremolo: false, lowOctave: false, melody: 0.72f, accompaniment: 0.58f);
            Theme(score, ThemeA, HarmonyA, 20, thirds: true, tremolo: true, lowOctave: false, melody: 0.84f, accompaniment: 0.66f);
            Theme(score, ThemeB, HarmonyB, 36, thirds: false, tremolo: false, lowOctave: false, melody: 0.76f, accompaniment: 0.6f);
            Theme(score, ThemeA, HarmonyA, 52, thirds: false, tremolo: true, lowOctave: true, melody: 0.92f, accompaniment: 0.72f);
            Ending(score, 68);
            return score.Sorted();
        }

        static void Theme(SongScore score, (int Bar, float Beat, int Midi, float Beats)[] theme, Chord[] harmony, int first, bool thirds,
            bool tremolo, bool lowOctave, float melody, float accompaniment)
        {
            for (int bar = 0; bar < harmony.Length; bar++) Accompany(score, first + bar, harmony[bar], accompaniment, lowOctave);

            foreach ((int bar, float beat, int midi, float beats) in theme)
            {
                int lower = thirds ? ThirdBelow(midi) : lowOctave ? midi - 12 : -1;
                if (tremolo && beats >= 1.5f)
                {
                    score.Tremolo(first + bar, beat, beats, midi, lower >= 0 ? lower : midi, melody);
                    continue;
                }

                score.Note(first + bar, beat, midi, melody);
                if (lower >= 0) score.Note(first + bar, beat, lower, melody * 0.8f);
            }
        }

        /// <summary>Oom-pah-pah: the bass on 1, a dyad on 2 and 3, below the tune's lowest notes.</summary>
        static void Accompany(SongScore score, int bar, Chord chord, float velocity, bool doubledBass)
        {
            int bass;
            int low;
            int high;
            switch (chord)
            {
                case Chord.F:
                    bass = F3;
                    low = A3;
                    high = C4;
                    break;
                case Chord.Dm:
                    bass = D3;
                    low = F3;
                    high = A3;
                    break;
                case Chord.G7:
                    bass = G3;
                    low = B3;
                    high = F4;
                    break;
                case Chord.A7:
                    bass = A3;
                    low = Cs4;
                    high = G4;
                    break;
                default:
                    bass = C3;
                    low = E3;
                    high = G3;
                    break;
            }

            score.Bass(bar, 0f, bass, velocity, doubledBass);
            score.Dyad(bar, 1f, low, high, velocity * 0.66f);
            score.Dyad(bar, 2f, low, high, velocity * 0.6f);
        }

        /// <summary>A C roll from C3 to C6, a last tremolo on E5 over C5, and the final chord on the next bar's downbeat.</summary>
        static void Ending(SongScore score, int first)
        {
            int[] roll = { C3, E3, G3, C4, E4, G4, C5, E5, G5, C6 };
            for (int i = 0; i < roll.Length; i++) score.Note(first, i * 0.2f, roll[i], 0.62f + 0.03f * i);
            score.Tremolo(first, 2f, 1f, E5, C5, 0.85f);
            foreach (int midi in new[] { C3, C4, E4, G4, C5, C6 }) score.Note(first + 1, 0f, midi, 1f);
        }
    }
}
