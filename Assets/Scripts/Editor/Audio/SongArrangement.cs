using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// One song's arrangement for marimba (GM-31, GM-32), written as code: a public-domain melody (traditional, or by a
    /// composer who died before 1911) in our own arrangement, in C major with every note within C3–C6, and its lesson tune
    /// (the melody alone, one note at a time, in phrases of 5–20 notes from their pickups). DemoSongBuilder writes each into
    /// Assets/Config/Demo/Song_&lt;AssetName&gt;.asset.
    /// </summary>
    public abstract class SongArrangement
    {
        // MIDI notes.
        protected const int C3 = 48, Cs3 = 49, D3 = 50, Ds3 = 51, E3 = 52, F3 = 53, Fs3 = 54, G3 = 55, Gs3 = 56, A3 = 57, As3 = 58, B3 = 59;
        protected const int C4 = 60, Cs4 = 61, D4 = 62, Ds4 = 63, E4 = 64, F4 = 65, Fs4 = 66, G4 = 67, Gs4 = 68, A4 = 69, As4 = 70, B4 = 71;
        protected const int C5 = 72, Cs5 = 73, D5 = 74, Ds5 = 75, E5 = 76, F5 = 77, Fs5 = 78, G5 = 79, Gs5 = 80, A5 = 81, As5 = 82, B5 = 83;
        protected const int C6 = 84;

        /// <summary>The lesson tune's velocity (it isn't heard at the song's dynamics).</summary>
        protected const float MelodyVelocity = 0.75f;

        /// <summary>The asset's name after "Song_": LaCucaracha.</summary>
        public abstract string AssetName { get; }

        public abstract string Title { get; }

        /// <summary>"Traditional (Mexico); arranged for marimba by Uay Balam Studios".</summary>
        public abstract string Credit { get; }

        /// <summary>The Songs panel's line (UI-13).</summary>
        public abstract string Line { get; }

        public abstract SongLevel Level { get; }

        public abstract string Meter { get; }

        public abstract float Bpm { get; }

        public abstract float LessonBpm { get; }

        public abstract float BeatsPerBar { get; }

        /// <summary>Where the tune starts (beats): the Surge comes after it, not in the intro.</summary>
        public abstract float IntroBeats { get; }

        /// <summary>The arrangement's notes in time order.</summary>
        public abstract List<DemoNote> Arrange();

        /// <summary>The lesson tune and the index of each phrase's first note.</summary>
        public abstract void Melody(List<DemoNote> melody, List<int> phraseStarts);

        /// <summary>
        /// A tune written as (bar, beat, note, length in beats) into the lesson melody, bar 0 at <paramref name="firstBar"/>;
        /// bar −1 holds the pickups.
        /// </summary>
        protected void AddTune(List<DemoNote> melody, (int Bar, float Beat, int Midi, float Beats)[] tune, int firstBar)
        {
            foreach ((int bar, float beat, int midi, _) in tune) melody.Add(new DemoNote((firstBar + bar) * BeatsPerBar + beat, midi, MelodyVelocity));
        }

        /// <summary>The diatonic third below a note of C major; −1 for a note outside the key (it plays alone).</summary>
        protected static int ThirdBelow(int midi)
        {
            int pc = midi % 12;
            switch (pc)
            {
                case 4:
                case 9:
                case 11:
                    return midi - 4; // E→C, A→F, B→G: a major third
                case 0:
                case 2:
                case 5:
                case 7:
                    return midi - 3; // C→A, D→B, F→D, G→E: a minor third
                default:
                    return -1;
            }
        }
    }
}
