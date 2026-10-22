using System.Text;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Development builds only: a world-space panel showing the 16 lanes, the detected chord and its confidence, mood,
    /// intensity, the Surge meter, Idle and FPS. Refreshes at DebugPanelRefreshHz into a cached StringBuilder with
    /// hand-formatted numbers, so it allocates nothing per refresh. Shown only while the dev-only "Reactive debug"
    /// option is on (default off); the text is toggled, not the GameObject, so it keeps hearing the setting.
    /// </summary>
    public sealed class ReactiveDebugPanel : MonoBehaviour
    {
        const int BarScale = 10; // characters per 1.0 of lane energy

        static readonly string[] LaneNames =
        {
            "C ", "C#", "D ", "D#", "E ", "F ", "F#", "G ", "G#", "A ", "A#", "B ", "Lo", "Mi", "Hi", "Gl",
        };

        [SerializeField] DebugConfig _config;
        [SerializeField] TextMeshPro _text;

        readonly StringBuilder _builder = new StringBuilder(1024);
        ReactiveGlobals _globals;
        SettingsModel _settings;
        float _sinceRefresh;
        float _fps;

        void Awake()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            gameObject.SetActive(false);
#else
            bool on = false;
            if (GameServices.Registry.TryGet(out _settings))
            {
                on = _settings.ReactiveDebug;
                _settings.Changed += OnSettingChanged;
            }

            _text.enabled = on;
#endif
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _globals);
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.ReactiveDebug) _text.enabled = _settings.ReactiveDebug;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) _fps = Mathf.Lerp(_fps, 1f / dt, 1f - Mathf.Exp(-dt / _config.DebugPanelFpsTau));

            _sinceRefresh += dt;
            if (_globals == null || !_text.enabled || _sinceRefresh < 1f / _config.DebugPanelRefreshHz) return;

            _sinceRefresh = 0f;
            Rebuild();
            _text.SetText(_builder);
        }

        void Rebuild()
        {
            ReactiveState state = _globals.State;
            HarmonyAnalyzer harmony = state.Harmony;
            StringBuilder b = _builder;
            b.Clear();

            b.Append("<mspace=0.6em>");
            float[] lanes = state.Visible;
            for (int lane = 0; lane < ReactiveState.LaneCount; lane++)
            {
                b.Append(LaneNames[lane]).Append(' ');
                b.Append('|', Mathf.Clamp(Mathf.RoundToInt(lanes[lane] * BarScale), 0, 15));
                b.Append('\n');
            }

            b.Append("</mspace>\nChord ");
            b.Append(NoteMath.LetterName(harmony.Root)).Append(harmony.Quality == ChordQuality.Minor ? "m" : "");
            b.Append("  conf ");
            AppendFixed(b, harmony.Confidence, 2);
            b.Append("\nMood ");
            AppendFixed(b, state.Mood, 2);
            b.Append("  Intensity ");
            AppendFixed(b, _globals.Density.Intensity, 2);
            b.Append("\nSurge ");
            AppendFixed(b, _globals.Surge.Meter, 1);
            b.Append(" env ");
            AppendFixed(b, _globals.Surge.Envelope, 2);
            b.Append(' ').Append(PhaseName(_globals.Surge.Phase));
            b.Append("\nIdle ");
            AppendFixed(b, _globals.Idle.Idle, 2);
            b.Append("  FPS ");
            AppendFixed(b, _fps, 0);
        }

        static string PhaseName(SurgePhase phase)
        {
            switch (phase)
            {
                case SurgePhase.Attack: return "attack";
                case SurgePhase.Hold: return "hold";
                case SurgePhase.Release: return "release";
                case SurgePhase.Cooldown: return "cooldown";
                default: return "ready";
            }
        }

        /// <summary>Appends a non-negative number with fixed decimals, digit by digit (no string allocation).</summary>
        static void AppendFixed(StringBuilder b, float value, int decimals)
        {
            if (value < 0f)
            {
                b.Append('-');
                value = -value;
            }

            int scale = 1;
            for (int i = 0; i < decimals; i++) scale *= 10;
            long scaled = (long)Mathf.Round(value * scale);
            long whole = scaled / scale;
            long fraction = scaled % scale;

            AppendDigits(b, whole, 1);
            if (decimals == 0) return;

            b.Append('.');
            AppendDigits(b, fraction, decimals);
        }

        static void AppendDigits(StringBuilder b, long value, int minDigits)
        {
            long divisor = 1;
            int digits = 1;
            while (divisor * 10 <= value)
            {
                divisor *= 10;
                digits++;
            }

            for (int i = digits; i < minDigits; i++) b.Append('0');
            for (; divisor > 0; divisor /= 10) b.Append((char)('0' + (int)(value / divisor % 10)));
        }
    }
}
