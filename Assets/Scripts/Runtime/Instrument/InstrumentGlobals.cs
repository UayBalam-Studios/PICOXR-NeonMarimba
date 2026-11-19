using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Pushes the instrument shader globals (GM-11, GM-11b, GM-18, GM-28): _NM_BarGlow, _NM_BarColor, _NM_BarHighlight
    /// (from the scale-highlight settings), _NM_Mallet and the mallet colors. The mallet rims (GM-11b) use two glow slots
    /// past the bars: each frame their glow is the hand's flash and their colour moves from the rim's teal to the struck
    /// note's colour with it. Array globals are set once at full length in Awake, before anything draws. While a lesson or the
    /// warm-up shows its cue (GM-32, GM-33: <see cref="SetLessonFocus"/>, every frame), the focus replaces the scale
    /// highlight and the next bar's glow breathes.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class InstrumentGlobals : MonoBehaviour
    {
        [SerializeField] InstrumentConfig _config;
        [SerializeField] MarimbaVisualConfig _visual;
        [SerializeField] InstrumentView _view;

        BarGlowState _glow;
        readonly float[] _highlight = new float[BarGlowState.Capacity];
        readonly Vector4[] _barColors = new Vector4[BarGlowState.Capacity];
        float _flashLeft;
        float _flashRight;
        Color _colorLeft;
        Color _colorRight;
        float _loopVisualScale = 1f;
        StrikeBus _bus;
        SettingsModel _settings;
        InstrumentLayout _layout;
        Demo.LessonFocus _focus = Demo.LessonFocus.None;
        float _focusLookAhead;
        float _focusRest;
        int _focusFrame = -1;
        bool _focusShown;

        void Awake()
        {
            _glow = new BarGlowState(_config);
            for (int i = 0; i < _highlight.Length; i++) _highlight[i] = 1f; // GM-28 highlight off

            Shader.SetGlobalFloatArray(ShaderIds.BarGlow, _glow.Values);
            Shader.SetGlobalFloatArray(ShaderIds.BarHighlight, _highlight);
            Shader.SetGlobalVectorArray(ShaderIds.BarColor, _barColors);
            Shader.SetGlobalVector(ShaderIds.Mallet, Vector4.zero);
            Shader.SetGlobalColor(ShaderIds.MalletColorLeft, Color.black);
            Shader.SetGlobalColor(ShaderIds.MalletColorRight, Color.black);
        }

        void Start()
        {
            _loopVisualScale = GameServices.Registry.Get<LooperConfig>().LoopVisualScale;
            _bus = GameServices.Registry.Get<StrikeBus>();
            _bus.Struck += OnStruck;
            _bus.Damped += OnDamped;
            _view.RangeChanged += OnRangeChanged;
            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            OnRangeChanged(_view.Layout);
        }

        void OnDestroy()
        {
            if (_bus != null)
            {
                _bus.Struck -= OnStruck;
                _bus.Damped -= OnDamped;
            }

            if (_view != null) _view.RangeChanged -= OnRangeChanged;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        /// <summary>
        /// GM-32, GM-33: this frame's lesson focus — the next bar lit and breathing, the look-ahead at
        /// <paramref name="lookAhead"/>, every other bar dimmed to <paramref name="rest"/> (labels included). Written every
        /// frame while a lesson or the warm-up shows its cue; when it stops, the scale highlight comes back.
        /// </summary>
        public void SetLessonFocus(in Demo.LessonFocus focus, float lookAhead, float rest)
        {
            _focus = focus;
            _focusLookAhead = lookAhead;
            _focusRest = rest;
            _focusFrame = Time.frameCount;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _glow.Tick(dt);
            float flashDecay = Mathf.Exp(-dt / _config.MalletFlashTau);
            _flashLeft *= flashDecay;
            _flashRight *= flashDecay;

            WriteRim(_visual.RimSlotLeft, _flashLeft, _colorLeft);
            WriteRim(_visual.RimSlotRight, _flashRight, _colorRight);
            ApplyFocus();
            Shader.SetGlobalFloatArray(ShaderIds.BarGlow, _glow.Values);
            Shader.SetGlobalVectorArray(ShaderIds.BarColor, _barColors);
            Shader.SetGlobalVector(ShaderIds.Mallet, new Vector4(_flashLeft, _flashRight, 0f, 0f));
        }

        /// <summary>A mallet rim's glow slot: the flash as its glow, teal fading to the struck note's colour as its colour.</summary>
        void WriteRim(int slot, float flash, Color note)
        {
            if (slot < 0 || slot >= BarGlowState.Capacity) return;

            _glow.Values[slot] = flash;
            _barColors[slot] = Color.Lerp(_visual.RimColor, note, Mathf.Clamp01(flash));
        }

        void OnStruck(StrikeEvent strike)
        {
            _glow.Strike(strike.BarIndex, strike.Velocity01, strike.FromLoop ? _loopVisualScale : 1f);
            if (!strike.IsPlayer) return; // loop and demo notes don't flash the mallets

            Color color = PitchColorMap.NoteColor(strike.Midi).linear;
            if (strike.Hand == Hand.Left)
            {
                _flashLeft = strike.Velocity01;
                _colorLeft = color;
                Shader.SetGlobalColor(ShaderIds.MalletColorLeft, _colorLeft);
            }
            else
            {
                _flashRight = strike.Velocity01;
                _colorRight = color;
                Shader.SetGlobalColor(ShaderIds.MalletColorRight, _colorRight);
            }
        }

        void OnDamped(DampEvent damp) => _glow.Damp(damp.BarIndex);

        void OnRangeChanged(InstrumentLayout layout)
        {
            _layout = layout;
            _glow.Clear();
            for (int i = 0; i < _barColors.Length; i++)
            {
                _barColors[i] = i < layout.BarCount ? (Vector4)PitchColorMap.NoteColor(layout[i].Midi).linear : Vector4.zero;
            }

            Shader.SetGlobalVectorArray(ShaderIds.BarColor, _barColors);
            Shader.SetGlobalFloat(ShaderIds.BarLowMidi, layout.LowMidi);   // the note lanterns find their bar by it
            UpdateHighlight();
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.ScaleHighlight || field == SettingField.ScaleRoot || field == SettingField.ScaleType) UpdateHighlight();
        }

        /// <summary>GM-28: _NM_BarHighlight from the scale settings (all 1 when highlighting is off), unless a lesson focus shows.</summary>
        void UpdateHighlight()
        {
            if (_settings == null || _focusShown) return;

            ScaleMath.FillHighlight(_layout, _settings.ScaleHighlight, _settings.ScaleRoot, _settings.ScaleType, _highlight);
            Shader.SetGlobalFloatArray(ShaderIds.BarHighlight, _highlight);
        }

        /// <summary>The lesson focus set this frame (or last, before this LateUpdate) replaces the scale highlight.</summary>
        void ApplyFocus()
        {
            bool active = _focus.IsActive && _focusFrame >= Time.frameCount - 1 && _layout != null;
            if (!active)
            {
                if (!_focusShown) return;

                _focusShown = false;
                UpdateHighlight();
                if (_settings == null)
                {
                    for (int i = 0; i < _highlight.Length; i++) _highlight[i] = 1f;
                    Shader.SetGlobalFloatArray(ShaderIds.BarHighlight, _highlight);
                }

                return;
            }

            _focusShown = true;
            Demo.LessonCue.FillHighlight(_layout.BarCount, _focus, _focusLookAhead, _focusRest, _highlight);
            Shader.SetGlobalFloatArray(ShaderIds.BarHighlight, _highlight);
            if (_focus.Next >= 0 && _focus.Next < _layout.BarCount)
            {
                float[] glow = _glow.Values;
                glow[_focus.Next] = Mathf.Max(glow[_focus.Next], _focus.Glow);
            }
        }
    }
}
