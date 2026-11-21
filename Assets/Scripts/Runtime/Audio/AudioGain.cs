using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>Volume math (GM-09, AUD-04). Plain C#, no AudioMixer.</summary>
    public static class AudioGain
    {
        public const int MaxStep = 10;

        /// <summary>A volume category step 0–10 → linear gain (step / 10)².</summary>
        public static float StepGain(int step)
        {
            float x = Mathf.Clamp(step, 0, MaxStep) / (float)MaxStep;
            return x * x;
        }

        /// <summary>Velocity gain in dB: VelocityDbMin × (1 − v ^ VelocityDbExponent).</summary>
        public static float VelocityDb(float velocity01, AudioConfig config) =>
            config.VelocityDbMin * (1f - Mathf.Pow(Mathf.Clamp01(velocity01), config.VelocityDbExponent));

        public static float VelocityGain(float velocity01, AudioConfig config) => DbToLinear(VelocityDb(velocity01, config));

        /// <summary>GM-09b: the velocity gain, capped at MaxNoteDb: the strength of the hit sets the volume, up to a ceiling.</summary>
        public static float NoteGain(float velocity01, AudioConfig config) =>
            DbToLinear(Mathf.Min(VelocityDb(velocity01, config), config.MaxNoteDb));

        public static float DbToLinear(float db) => Mathf.Pow(10f, db / 20f);

        /// <summary>A voice's volume: AudioGain(Master) × AudioGain(Instrument) × the note's capped velocity gain.</summary>
        public static float InstrumentVolume(float velocity01, int masterStep, int instrumentStep, AudioConfig config) =>
            StepGain(masterStep) * StepGain(instrumentStep) * NoteGain(velocity01, config);
    }
}
