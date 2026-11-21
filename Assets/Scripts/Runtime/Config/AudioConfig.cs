using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Voice playback and volume tunables (GM-09, AUD-04).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Audio Config", fileName = "AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Header("Velocity gain (GM-09)")]
        [Tooltip("Velocity gain dB = VelocityDbMin x (1 - velocity ^ VelocityDbExponent).")]
        public float VelocityDbMin = -24f;
        public float VelocityDbExponent = 0.6f;
        [Tooltip("GM-09b: the loudest any one marimba note plays (dB, before the Master and Instrument volumes): harder hits, slides, loop and song notes all stop here.")]
        public float MaxNoteDb = -3f;

        [Header("Instrument voices (GM-09, TECH-09)")]
        public int VoiceCount = 32;
        public int MaxVoicesPerNote = 2;
        public float InstrumentSpatialBlend = 0.6f;
        public float InstrumentMinDistance = 1.0f;
        public float InstrumentMaxDistance = 30f;
        public float InstrumentSpread = 60f;
        public float StopAllFadeSeconds = 0.10f;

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
