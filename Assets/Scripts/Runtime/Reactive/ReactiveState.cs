using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// The reactive state (GM-13): 16 lanes (0–11 pitch classes, 12 Low, 13 Mid, 14 High, 15 Global) fed by strikes
    /// and decaying per lane group; visible lane energy for small elements; KeyColor from the harmony analyzer or the
    /// last note; and Mood (0 minor, 1 major). Ticked each frame with unscaled dt; <see cref="Paused"/> freezes it.
    /// Allocates nothing after construction.
    /// </summary>
    public sealed class ReactiveState
    {
        public const int LaneCount = 16;
        public const int LaneLow = 12;
        public const int LaneMid = 13;
        public const int LaneHigh = 14;
        public const int LaneGlobal = 15;

        readonly ReactiveConfig _config;
        readonly float _loopScale;
        readonly float[] _raw = new float[LaneCount];
        readonly float[] _visible = new float[LaneCount];
        float _targetHue;
        float _laneGainScale;

        public ReactiveState(ReactiveConfig config, float loopReactiveScale)
        {
            _config = config;
            _loopScale = loopReactiveScale;
            Harmony = new HarmonyAnalyzer(config);
            SetLevel(config.ReactivityDefault);
            KeyHue = config.StartHue;
            _targetHue = config.StartHue;
            LastNoteHue = config.StartHue;
            Mood = config.MoodStart;
        }

        public HarmonyAnalyzer Harmony { get; }

        /// <summary>Raw lane energy 0..LaneMax.</summary>
        public float[] Raw => _raw;

        /// <summary>Visible lane energy: raw with a short attack, equal to raw while falling.</summary>
        public float[] Visible => _visible;

        /// <summary>Smoothed key hue in degrees.</summary>
        public float KeyHue { get; private set; }

        public float LastNoteHue { get; private set; }

        /// <summary>HSV(KeyHue, KeySaturation, 1), gamma space.</summary>
        public Color KeyColor => Color.HSVToRGB(KeyHue / 360f, _config.KeySaturation, 1f);

        public float Mood { get; private set; }

        public bool Paused { get; set; }

        public void SetLevel(ReactivityLevel level) => _laneGainScale = _config.GetLevel(level).LaneGainScale;

        public static int RegisterLane(int midi, ReactiveConfig config)
        {
            if (midi <= config.LowMaxMidi) return LaneLow;
            return midi <= config.MidMaxMidi ? LaneMid : LaneHigh;
        }

        public void Strike(int midi, float velocity01, bool fromLoop)
        {
            float v = fromLoop ? velocity01 * _loopScale : velocity01;
            int pitchClass = NoteMath.PitchClass(midi);

            Add(pitchClass, v * _config.LaneGain * _laneGainScale);
            Add(RegisterLane(midi, _config), v * _config.RegisterGain);
            Add(LaneGlobal, v * _config.GlobalGain);

            Harmony.AddNote(pitchClass, v);
            LastNoteHue = PitchColorMap.Hue(pitchClass);
        }

        /// <param name="idle">IdleTracker.Idle (0..1); in Idle the mood drifts back to 0.5.</param>
        public void Tick(float dt, float idle = 0f)
        {
            if (Paused || dt <= 0f) return;

            DecayLanes(dt);
            UpdateVisible(dt);
            Harmony.Tick(dt);

            bool confident = Harmony.Confidence >= _config.ChordConfidenceThreshold;
            _targetHue = confident ? PitchColorMap.Hue(Harmony.Root) : LastNoteHue;
            float eased = PitchColorMap.LerpHue(KeyHue, _targetHue, 1f - Mathf.Exp(-dt / _config.KeyHueTau));
            float turn = _config.KeyHueMaxSpeed * dt;
            KeyHue = Mathf.Repeat(KeyHue + Mathf.Clamp(Mathf.DeltaAngle(KeyHue, eased), -turn, turn), 360f);

            if (confident)
            {
                float target = Harmony.Quality == ChordQuality.Major ? 1f : 0f;
                Mood = Mathf.Lerp(Mood, target, 1f - Mathf.Exp(-dt / _config.MoodTau));
            }
            else if (idle > 0f)
            {
                Mood = Mathf.Lerp(Mood, 0.5f, 1f - Mathf.Exp(-dt / _config.MoodIdleTau));
            }
        }

        /// <summary>Resets lanes, harmony, key and mood (scenario switch keeps them; tests and boot use this).</summary>
        public void Clear()
        {
            System.Array.Clear(_raw, 0, LaneCount);
            System.Array.Clear(_visible, 0, LaneCount);
            Harmony.Clear();
            KeyHue = _targetHue = LastNoteHue = _config.StartHue;
            Mood = _config.MoodStart;
        }

        void Add(int lane, float amount)
        {
            _raw[lane] = Mathf.Min(_raw[lane] + amount, _config.LaneMax);
        }

        void DecayLanes(float dt)
        {
            float pitch = Mathf.Exp(-dt / _config.DecayPitch);
            for (int i = 0; i < 12; i++) _raw[i] *= pitch;

            _raw[LaneLow] *= Mathf.Exp(-dt / _config.DecayLow);
            _raw[LaneMid] *= Mathf.Exp(-dt / _config.DecayMid);
            _raw[LaneHigh] *= Mathf.Exp(-dt / _config.DecayHigh);
            _raw[LaneGlobal] *= Mathf.Exp(-dt / _config.DecayGlobal);
        }

        void UpdateVisible(float dt)
        {
            float attack = 1f - Mathf.Exp(-dt / _config.VisibleAttackTau);
            for (int i = 0; i < LaneCount; i++)
            {
                _visible[i] = _raw[i] > _visible[i] ? _visible[i] + (_raw[i] - _visible[i]) * attack : _raw[i];
            }
        }
    }
}
