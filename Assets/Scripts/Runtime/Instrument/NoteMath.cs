using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>MIDI note model (GM-01). MIDI note numbers follow C4 = 60.</summary>
    public static class NoteMath
    {
        public const int LowestMidi = 36;  // C2: lowest note of any range and of the sample bank
        public const int HighestMidi = 96; // C7

        static readonly string[] LetterNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
        static readonly string[] SolfegeNames = { "Do", "Do#", "Re", "Re#", "Mi", "Fa", "Fa#", "Sol", "Sol#", "La", "La#", "Ti" };

        public static float MidiToHz(int midi, float a4Hz) => a4Hz * Mathf.Pow(2f, (midi - 69) / 12f);

        public static int PitchClass(int midi) => ((midi % 12) + 12) % 12;

        public static int Octave(int midi) => Mathf.FloorToInt(midi / 12f) - 1;

        public static bool IsAccidentalPitchClass(int pitchClass)
        {
            switch (pitchClass)
            {
                case 1:
                case 3:
                case 6:
                case 8:
                case 10:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsAccidental(int midi) => IsAccidentalPitchClass(PitchClass(midi));

        public static string LetterName(int pitchClass) => LetterNames[PitchClass(pitchClass)];

        /// <summary>Fixed-do solfège; B is "Ti", or "Si" when <paramref name="si"/> (Spanish and Chinese, UI-18).</summary>
        public static string SolfegeName(int pitchClass, bool si = false) => si && PitchClass(pitchClass) == 11 ? "Si" : SolfegeNames[PitchClass(pitchClass)];

        /// <summary>Position on the circle of fifths: (pc × 7) mod 12.</summary>
        public static int FifthsIndex(int pitchClass) => (PitchClass(pitchClass) * 7) % 12;

        /// <summary>Register fraction t(m) = clamp01((m − 36) / 60), used by the layout tapers and the decay.</summary>
        public static float RegisterT(int midi) => Mathf.Clamp01((midi - LowestMidi) / 60f);

        /// <summary>
        /// Fundamental T60 in seconds: exp(lerp(ln 3.0, ln 0.55, t(m))). Shared by the sample generator and the voice
        /// allocator.
        /// </summary>
        public static float T60Fundamental(int midi) =>
            Mathf.Exp(Mathf.Lerp(Mathf.Log(3.0f), Mathf.Log(0.55f), RegisterT(midi)));
    }
}
