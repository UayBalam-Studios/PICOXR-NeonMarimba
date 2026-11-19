using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>The notice texts (UI-07); the view formats them, with a value where one is shown.</summary>
    public enum NoticeKind
    {
        /// <summary>"Height 0.94 m" (value: meters).</summary>
        Height,

        /// <summary>"Instrument re-centered".</summary>
        Recentered,

        /// <summary>"Range: Standard" (value: the RangePreset).</summary>
        Range,

        /// <summary>"Loop: recording" (Phase 7).</summary>
        LoopRecording,

        /// <summary>"Loop: 4 layers max" (Phase 7).</summary>
        LoopMaxLayers,

        /// <summary>"Loop cleared" (Phase 7).</summary>
        LoopCleared,

        /// <summary>"Calibrated".</summary>
        Calibrated,

        /// <summary>"Now playing · La Golondrina" (GM-31; value: the song's index).</summary>
        NowPlaying,

        /// <summary>"Learnt · La Golondrina" (GM-32; value: the song's index).</summary>
        Learnt,

        /// <summary>"Learn a song · Pause › Songs" (GM-32, once).</summary>
        SongsHint,

        /// <summary>"Warm-up done" (GM-33).</summary>
        WarmupDone,
    }

    /// <summary>
    /// The notice slot (UI-07), plain C#: one notice at a time, the newest replaces the current one; each lives
    /// NoticeSeconds in all (or its own time), fading in and out over FadeSeconds at either end. A notice is a kind and a
    /// value, so posting one allocates nothing.
    /// </summary>
    public sealed class NoticeQueue
    {
        readonly float _defaultSeconds;
        readonly float _fadeSeconds;
        float _seconds;
        float _age = -1f;

        public NoticeQueue(float seconds, float fadeSeconds)
        {
            _defaultSeconds = seconds;
            _seconds = seconds;
            _fadeSeconds = fadeSeconds;
        }

        public NoticeKind Kind { get; private set; }
        public float Value { get; private set; }

        /// <summary>Increments on every post, so the view knows to set new text.</summary>
        public int Version { get; private set; }

        public bool Visible => _age >= 0f;

        public float Alpha
        {
            get
            {
                if (!Visible) return 0f;

                float fade = Mathf.Max(0.0001f, _fadeSeconds);
                return Mathf.Clamp01(Mathf.Min(_age / fade, (_seconds - _age) / fade));
            }
        }

        /// <param name="seconds">How long this notice stays; NoticeSeconds when not positive.</param>
        public void Post(NoticeKind kind, float value = 0f, float seconds = 0f)
        {
            Kind = kind;
            Value = value;
            Version++;
            _seconds = seconds > 0f ? seconds : _defaultSeconds;
            _age = 0f;
        }

        public void Tick(float dt)
        {
            if (_age < 0f) return;

            _age += dt;
            if (_age >= _seconds) _age = -1f;
        }
    }
}
