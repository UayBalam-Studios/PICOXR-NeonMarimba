using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Voice playback, mix and volume tunables (GM-09, GM-09c, AUD-04, AUD-08).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Audio Config", fileName = "AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Header("Velocity gain (GM-09)")]
        [Tooltip("Velocity gain dB = VelocityDbMin x (1 - velocity ^ VelocityDbExponent).")]
        public float VelocityDbMin = -24f;
        public float VelocityDbExponent = 0.6f;
        [Tooltip("GM-09b: the loudest any one marimba note plays (dB, before the Master and Instrument volumes): harder hits, slides, loop and song notes all stop here.")]
        public float MaxNoteDb = -3f;

        [Header("Instrument voices (GM-09, GM-09c, TECH-09)")]
        [Tooltip("AudioSources in the pool: Polyphony voices that sound plus spares, so a voice taken back for a new note fades out on its own source while the new note starts on another.")]
        public int VoiceCount = 64;
        [Tooltip("GM-09c: voices that sound at once. A new note past it takes back the quietest, which fades over StealFadeSeconds.")]
        public int Polyphony = 48;
        [Tooltip("Voices one note sounds at once: striking a bar again past it takes back that note's oldest voice, which fades over StealFadeSeconds.")]
        public int MaxVoicesPerNote = 2;
        [Tooltip("GM-09c: a voice taken back for a new note fades out over this (s) instead of being cut (a cut clicks).")]
        public float StealFadeSeconds = 0.05f;
        public float InstrumentSpatialBlend = 0.6f;
        public float InstrumentMinDistance = 1.0f;
        public float InstrumentMaxDistance = 30f;
        public float InstrumentSpread = 60f;
        public float StopAllFadeSeconds = 0.10f;

        [Header("Mix limiter (AUD-08)")]
        [Tooltip("A zero-latency peak limiter on the whole mix, so many notes sounding together never clip the output.")]
        public bool LimiterEnabled = true;
        [Tooltip("The mix never goes above this (dBFS); below it the limiter does nothing.")]
        public float LimiterCeilingDb = -1f;
        [Tooltip("How fast the limiter lets go once the mix falls back under the ceiling (s, the envelope's time constant).")]
        public float LimiterReleaseSeconds = 0.1f;

        [Header("Ambience (AUD-03, XR-09)")]
        [Tooltip("Crossfade between scenario ambience beds (s).")]
        public float AmbienceCrossfadeSeconds = 0.5f;
        [Tooltip("Ambience ducks by this much while paused (dB).")]
        public float PauseAmbienceDuckDb = -12f;
        [Tooltip("How fast the pause duck moves (s).")]
        public float AmbienceDuckFadeSeconds = 0.3f;

        [Header("Reverb (AUD-02)")]
        public float ReverbZoneMinDistance = 50f;
        public float ReverbZoneMaxDistance = 60f;

        [Header("Volume steps 0-10 (AUD-04)")]
        public int DefaultMasterStep = 8;
        public int DefaultInstrumentStep = 10;
        public int DefaultAmbienceStep = 6;
        public int DefaultClicksStep = 6;
    }
}
