using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// La Golondrina (GM-31): Narciso Serradell Sevilla's canción of 1862 (he died in 1910; the melody is in the public
    /// domain), its verse read from the 1883 Galveston edition (Thos. Goggan &amp; Bro., the Lester S. Levy collection) in F,
    /// moved to C, its dotted rhythms evened to eighths; in our own arrangement for marimba. 4/4 at 80 bpm, about 66 s:
    /// - intro (4 bars): music-box arpeggios over C, F, G7, C, a soft bass on each downbeat, the verse's pickup at its end;
    /// - verse (8 bars): the tune over an oom-pah (bass on 1 and 3, a dyad on 2 and 4);
    /// - verse 2 (8 bars): the tune in thirds, its long notes in tremolo, the bass doubled: the densest part;
    /// - ending (2 bars): a C roll from C3 to C6, a last tremolo and the final chord.
    /// Lesson: the verse, in four phrases ("¿A dónde irá veloz y fatigada / la golondrina que de aquí se va? / ¡Oh, si en el
    /// aire se hallará extraviada / buscando abrigo y no lo encontrará!", as tunes, without the words).
    /// </summary>
    public sealed class LaGolondrinaArrangement : SongArrangement
    {
        const int Seed = 1862;

        enum Chord { C, F, G, G7, Dm }

        /// <summary>The verse (bar 0–7, beat, note, length in beats); bar −1 holds the pickup.</summary>
        static readonly (int Bar, float Beat, int Midi, float Beats)[] Tune =
        {
            (-1, 2.5f, G4, 0.5f), (-1, 3f, C5, 0.5f), (-1, 3.5f, D5, 0.5f),
            (0, 0f, E5, 1.5f), (0, 1.5f, D5, 0.5f), (0, 2f, E5, 0.5f), (0, 2.5f, F5, 0.5f), (0, 3f, G5, 0.5f), (0, 3.5f, A5, 0.5f),
            (1, 0f, A5, 1.25f), (1, 1.25f, G5, 0.25f), (1, 1.5f, F5, 0.25f), (1, 1.75f, E5, 0.25f), (1, 2f, D5, 0.5f),
            (1, 2.5f, G4, 0.5f), (1, 3f, C5, 0.5f), (1, 3.5f, D5, 0.5f),
            (2, 0f, E5, 1.5f), (2, 1.5f, G5, 0.5f), (2, 2f, Fs5, 0.5f), (2, 2.5f, G5, 0.5f), (2, 3f, A5, 0.5f), (2, 3.5f, G5, 0.5f),
            (3, 0f, D5, 1.5f), (3, 1.5f, F5, 0.25f), (3, 1.75f, E5, 0.25f), (3, 2f, D5, 0.5f),
            (3, 2.5f, G4, 0.5f), (3, 3f, C5, 0.5f), (3, 3.5f, D5, 0.5f),
            (4, 0f, E5, 1.5f), (4, 1.5f, D5, 0.5f), (4, 2f, C5, 0.5f), (4, 2.5f, C6, 0.5f), (4, 3f, C6, 0.5f), (4, 3.5f, B5, 0.5f),
            (5, 0f, C6, 2f), (5, 2f, A5, 0.5f), (5, 2.5f, A5, 0.5f), (5, 3f, F5, 0.5f), (5, 3.5f, D5, 0.5f),
            (6, 0f, E5, 1.5f), (6, 1.5f, G5, 0.5f), (6, 2f, Fs5, 0.5f), (6, 2.5f, G5, 0.5f), (6, 3f, F5, 0.5f), (6, 3.5f, D5, 0.5f),
            (7, 0f, C5, 2.5f),
        };

        static readonly int[] PhraseStarts = { 0, 14, 27, 36 };

        /// <summary>The verse's harmony, two halves of a bar each (C C | G7 G7 | … | C G7 | C C).</summary>
        static readonly Chord[] Halves =
        {
            Chord.C, Chord.C, Chord.G7, Chord.G7, Chord.C, Chord.C, Chord.G, Chord.G,
            Chord.C, Chord.C, Chord.Dm, Chord.Dm, Chord.C, Chord.G7, Chord.C, Chord.C,
        };

        public override string AssetName => "LaGolondrina";
        public override string Title => "La Golondrina";
        public override string Credit => "Narciso Serradell Sevilla (1862); arranged for marimba by Uay Balam Studios";
        public override string Line => "Narciso Serradell · 1862 · Canción";
        public override SongLevel Level => SongLevel.Medium;
        public override string Meter => "4/4";
        public override float Bpm => 80f;
        public override float LessonBpm => 66f;
        public override float BeatsPerBar => 4f;
        public override float IntroBeats => 4 * 4f;

        public override void Melody(List<DemoNote> melody, List<int> phraseStarts)
        {
            AddTune(melody, Tune, 1);
            phraseStarts.AddRange(PhraseStarts);
        }

        public override List<DemoNote> Arrange()
        {
            var score = new SongScore(Seed, BeatsPerBar, 9);
            Intro(score);
            Verse(score, 4, thirds: false, melody: 0.72f, accompaniment: 0.58f, doubledBass: false);
            Verse(score, 12, thirds: true, melody: 0.88f, accompaniment: 0.68f, doubledBass: true);
            Ending(score, 20);
            return score.Sorted();
        }

        /// <summary>Music-box arpeggios in sixteenths, high and soft, over C F G7 C; the verse's pickup ends the last bar.</summary>
        static void Intro(SongScore score)
        {
            int[][] arpeggios =
            {
                new[] { C5, E5, G5, C6, G5, E5, C5, E5 },
                new[] { A4, C5, F5, A5, F5, C5, A4, C5 },
                new[] { G4, B4, D5, F5, D5, B4, G4, B4 },
                new[] { C5, E5, G5, C6, G5, E5, C5, E5 },
            };
            int[] bass = { C3, F3, G3, C3 };
            for (int bar = 0; bar < 4; bar++)
            {
                score.Note(bar, 0f, bass[bar], 0.5f);
                int steps = bar == 3 ? 10 : 16; // the last bar leaves room for the pickup
                for (int i = 0; i < steps; i++) score.Note(bar, i * 0.25f, arpeggios[bar][i % 8], 0.42f + 0.02f * bar + (i % 4 == 0 ? 0.08f : 0f));
            }
        }

        static void Verse(SongScore score, int first, bool thirds, float melody, float accompaniment, bool doubledBass)
        {
            for (int bar = 0; bar < 8; bar++)
            {
                Accompany(score, first + bar, 0f, Halves[bar * 2], accompaniment, doubledBass);
                Accompany(score, first + bar, 2f, Halves[bar * 2 + 1], accompaniment, doubledBass);
            }

            foreach ((int bar, float beat, int midi, float beats) in Tune)
            {
                int lower = ThirdBelow(midi);
                if (thirds && beats >= 1.5f)
                {
                    score.Tremolo(first + bar, beat, beats, midi, lower >= 0 ? lower : midi, melody);
                    continue;
                }

                score.Note(first + bar, beat, midi, melody);
                if (thirds && lower >= 0) score.Note(first + bar, beat, lower, melody * 0.8f);
            }
        }

        /// <summary>Half a bar of oom-pah: the bass on the half's first beat, a dyad on its second.</summary>
        static void Accompany(SongScore score, int bar, float beat, Chord chord, float velocity, bool doubledBass)
        {
            switch (chord)
            {
                case Chord.F:
                    score.Bass(bar, beat, beat < 1f ? F3 : C3, velocity, doubledBass);
                    score.Dyad(bar, beat + 1f, A3, C4, velocity * 0.7f);
                    break;
                case Chord.G:
                    score.Bass(bar, beat, beat < 1f ? G3 : D3, velocity, doubledBass);
                    score.Dyad(bar, beat + 1f, B3, D4, velocity * 0.7f);
                    break;
                case Chord.G7:
                    score.Bass(bar, beat, beat < 1f ? G3 : D3, velocity, doubledBass);
                    score.Dyad(bar, beat + 1f, B3, F4, velocity * 0.7f);
                    break;
                case Chord.Dm:
                    score.Bass(bar, beat, beat < 1f ? D3 : A3, velocity, doubledBass);
                    score.Dyad(bar, beat + 1f, D4, F4, velocity * 0.7f);
                    break;
                default:
                    score.Bass(bar, beat, beat < 1f ? C3 : G3, velocity, doubledBass);
                    score.Dyad(bar, beat + 1f, C4, E4, velocity * 0.7f);
                    break;
            }
        }

        /// <summary>A C roll from C3 to C6, a tremolo on E5 over C5, and the final chord on the next bar's downbeat.</summary>
        static void Ending(SongScore score, int first)
        {
            int[] roll = { C3, E3, G3, C4, E4, G4, C5, E5, G5, C6 };
            for (int i = 0; i < roll.Length; i++) score.Note(first, i * 0.25f, roll[i], 0.62f + 0.03f * i);
            score.Tremolo(first, 2.5f, 1.5f, E5, C5, 0.85f);
            foreach (int midi in new[] { C3, C4, E4, G4, C5, C6 }) score.Note(first + 1, 0f, midi, 1f);
        }
    }
}
