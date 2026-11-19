using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Jarabe Tapatío (GM-31): the traditional dance of Jalisco (after Jesús González Rubio, who died in 1874; the melody is
    /// in the public domain), its two strains read from a community transcription (The Session, tune 25950, in G) and moved
    /// to C; in our own arrangement for marimba. 6/8 at 116 dotted quarters (a beat here is a dotted quarter, an eighth a
    /// third of it), about 54 s:
    /// - vamp (2 bars): the bass and a dyad, the A strain's pickup at its end;
    /// - A (8 bars) twice: the famous strain over a son's bass (on each beat) and dyads (on each beat's last eighth);
    /// - B (8 bars): the second strain, over D7 and G;
    /// - A, B in thirds, then A in thirds with its long notes in tremolo, the bass doubled: the densest part;
    /// - ending (2 bars): a C roll from C3 to C6 and the final chord.
    /// Lesson: the A strain, in four phrases.
    /// </summary>
    public sealed class JarabeTapatioArrangement : SongArrangement
    {
        const int Seed = 1874;
        const float E = 1f / 3f; // an eighth, in beats

        enum Chord { C, G, G7, D7 }

        /// <summary>The A strain (bar 0–7, eighth, note, length in eighths); bar −1 holds its pickup.</summary>
        static readonly (int Bar, int Eighth, int Midi, int Eighths)[] StrainA =
        {
            (-1, 4, G5, 1), (-1, 5, Fs5, 1),
            (0, 0, G5, 1), (0, 1, E5, 1), (0, 2, Ds5, 1), (0, 3, E5, 1), (0, 4, C5, 1), (0, 5, B4, 1),
            (1, 0, C5, 1), (1, 1, G4, 2), (1, 4, E4, 1), (1, 5, F4, 1),
            (2, 0, G4, 1), (2, 1, A4, 1), (2, 2, B4, 1), (2, 3, C5, 1), (2, 4, D5, 1), (2, 5, E5, 1),
            (3, 0, F5, 1), (3, 1, D5, 2), (3, 4, F5, 1), (3, 5, E5, 1),
            (4, 0, F5, 1), (4, 1, D5, 1), (4, 2, Cs5, 1), (4, 3, D5, 1), (4, 4, B4, 1), (4, 5, As4, 1),
            (5, 0, B4, 1), (5, 1, G4, 2), (5, 4, G5, 1), (5, 5, F5, 1),
            (6, 0, G5, 1), (6, 1, A5, 1), (6, 2, G5, 1), (6, 3, F5, 1), (6, 4, E5, 1), (6, 5, D5, 1),
            (7, 0, C5, 2),
        };

        /// <summary>The B strain (bar 0–7); bar −1 holds its pickup.</summary>
        static readonly (int Bar, int Eighth, int Midi, int Eighths)[] StrainB =
        {
            (-1, 4, D5, 1), (-1, 5, D5, 1),
            (0, 0, D5, 1), (0, 1, A4, 1), (0, 2, A4, 1), (0, 3, A4, 1), (0, 4, B4, 1), (0, 5, C5, 1),
            (1, 0, C5, 1), (1, 1, B4, 2), (1, 4, D5, 1), (1, 5, D5, 1),
            (2, 0, D5, 1), (2, 1, A4, 1), (2, 2, A4, 1), (2, 3, A4, 1), (2, 4, B4, 1), (2, 5, C5, 1),
            (3, 0, C5, 1), (3, 1, B4, 2), (3, 4, D5, 1), (3, 5, D5, 1),
            (4, 0, D5, 1), (4, 1, A4, 1), (4, 2, A4, 1), (4, 3, A4, 1), (4, 4, B4, 1), (4, 5, C5, 1),
            (5, 0, C5, 1), (5, 1, B4, 2), (5, 4, D5, 1), (5, 5, D5, 1),
            (6, 0, D5, 1), (6, 1, E5, 1), (6, 2, D5, 1), (6, 3, C5, 1), (6, 4, B4, 1), (6, 5, A4, 1),
            (7, 0, G4, 2),
        };

        static readonly Chord[] HarmonyA = { Chord.C, Chord.C, Chord.C, Chord.G7, Chord.G7, Chord.G7, Chord.G7, Chord.C };
        static readonly Chord[] HarmonyB = { Chord.D7, Chord.G, Chord.D7, Chord.G, Chord.D7, Chord.G, Chord.D7, Chord.G };

        static readonly int[] PhraseStarts = { 0, 12, 22, 30 };

        public override string AssetName => "JarabeTapatio";
        public override string Title => "Jarabe Tapatío";
        public override string Credit => "Traditional (Jalisco, after Jesús González Rubio); arranged for marimba by Uay Balam Studios";
        public override string Line => "Traditional · Jalisco · Jarabe";
        public override SongLevel Level => SongLevel.Hard;
        public override string Meter => "6/8";
        public override float Bpm => 116f;
        public override float LessonBpm => 84f;
        public override float BeatsPerBar => 2f;
        public override float IntroBeats => 2 * 2f;

        public override void Melody(List<DemoNote> melody, List<int> phraseStarts)
        {
            foreach ((int bar, int eighth, int midi, _) in StrainA) melody.Add(new DemoNote((1 + bar) * BeatsPerBar + eighth * E, midi, MelodyVelocity));
            phraseStarts.AddRange(PhraseStarts);
        }

        public override List<DemoNote> Arrange()
        {
            var score = new SongScore(Seed, BeatsPerBar, 6);
            Accompany(score, 0, Chord.C, 0.55f, false);
            Accompany(score, 1, Chord.C, 0.6f, false);

            Strain(score, StrainA, HarmonyA, 2, thirds: false, tremolo: false, melody: 0.74f, accompaniment: 0.6f);
            Strain(score, StrainA, HarmonyA, 10, thirds: false, tremolo: false, melody: 0.78f, accompaniment: 0.62f);
            Strain(score, StrainB, HarmonyB, 18, thirds: false, tremolo: false, melody: 0.72f, accompaniment: 0.6f);
            Strain(score, StrainA, HarmonyA, 26, thirds: false, tremolo: false, melody: 0.8f, accompaniment: 0.64f);
            Strain(score, StrainB, HarmonyB, 34, thirds: true, tremolo: false, melody: 0.84f, accompaniment: 0.68f);
            Strain(score, StrainA, HarmonyA, 42, thirds: true, tremolo: true, melody: 0.92f, accompaniment: 0.74f, doubledBass: true);
            Ending(score, 50);
            return score.Sorted();
        }

        static void Strain(SongScore score, (int Bar, int Eighth, int Midi, int Eighths)[] strain, Chord[] harmony, int first, bool thirds,
            bool tremolo, float melody, float accompaniment, bool doubledBass = false)
        {
            for (int bar = 0; bar < harmony.Length; bar++) Accompany(score, first + bar, harmony[bar], accompaniment, doubledBass);

            foreach ((int bar, int eighth, int midi, int eighths) in strain)
            {
                int lower = thirds ? ThirdBelow(midi) : -1;
                float beat = eighth * E;
                if (tremolo && eighths >= 2)
                {
                    score.Tremolo(first + bar, beat, eighths * E, midi, lower >= 0 ? lower : midi, melody);
                    continue;
                }

                score.Note(first + bar, beat, midi, melody);
                if (lower >= 0) score.Note(first + bar, beat, lower, melody * 0.8f);
            }
        }

        /// <summary>The son's accompaniment: the bass on each beat (root, then fifth), a dyad on each beat's last eighth.</summary>
        static void Accompany(SongScore score, int bar, Chord chord, float velocity, bool doubledBass)
        {
            int root;
            int fifth;
            int low;
            int high;
            switch (chord)
            {
                case Chord.G:
                    root = G3;
                    fifth = D3;
                    low = B3;
                    high = D4;
                    break;
                case Chord.G7:
                    root = G3;
                    fifth = D3;
                    low = F3;
                    high = B3;
                    break;
                case Chord.D7:
                    root = D3;
                    fifth = A3;
                    low = Fs3;
                    high = C4;
                    break;
                default:
                    root = C3;
                    fifth = G3;
                    low = E3;
                    high = G3;
                    break;
            }

            score.Bass(bar, 0f, root, velocity, doubledBass);
            score.Dyad(bar, 2 * E, low, high, velocity * 0.66f);
            score.Bass(bar, 1f, fifth, velocity * 0.9f, doubledBass);
            score.Dyad(bar, 1f + 2 * E, low, high, velocity * 0.6f);
        }

        /// <summary>A C roll from C3 to C6 over the bar, and the final chord on the next bar's downbeat.</summary>
        static void Ending(SongScore score, int first)
        {
            int[] roll = { C3, E3, G3, C4, E4, G4, C5, E5, G5, C6 };
            for (int i = 0; i < roll.Length; i++) score.Note(first, i * 0.15f, roll[i], 0.62f + 0.03f * i);
            score.Tremolo(first, 1.5f, 0.5f, E5, C5, 0.85f);
            foreach (int midi in new[] { C3, C4, E4, G4, C5, C6 }) score.Note(first + 1, 0f, midi, 1f);
        }
    }
}
