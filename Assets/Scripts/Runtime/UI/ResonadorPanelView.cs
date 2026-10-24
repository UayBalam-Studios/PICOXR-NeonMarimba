using System;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The RESONADOR (UI-12, mockup "Selva Surge"): an in-world display just past the marimba's end on the side opposite
    /// the looper (the non-dominant hand's side, mirrored with handedness), following the size and slide, turned toward
    /// the player and tilted back (SidePanelPose). Header
    /// "CEIBA-07 · N CH" (N = the bar count) and eight meters (the six bands, rms and onset from ChannelState) with 0–99
    /// readouts, refreshed at ResonadorRefreshHz without allocating. It has no raycaster, so the ray passes through it.
    /// A child of the InstrumentAnchor; shown only in Play (PanelRouter).
    /// </summary>
    public sealed class ResonadorPanelView : MonoBehaviour
    {
        const int MeterCount = 8;

        [SerializeField] UIConfig _config;
        [SerializeField] Canvas _canvas;
        [SerializeField] TMP_Text _header;
        [Tooltip("Horizontal filled images: low, lowmid, mid, presence, brilliance, click, rms, onset.")]
        [SerializeField] Image[] _meters = Array.Empty<Image>();
        [SerializeField] TMP_Text[] _readouts = Array.Empty<TMP_Text>();

        readonly char[] _digits = new char[2];
        readonly int[] _shown = new int[MeterCount];
        ReactiveGlobals _reactive;
        SettingsModel _settings;
        InstrumentAnchor _anchor;
        InstrumentConfig _instrument;
        float _sinceRefresh;
        bool _visible;

        void Awake()
        {
            _canvas.enabled = false;
            for (int i = 0; i < MeterCount; i++) _shown[i] = -1;
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _reactive);
            GameServices.Registry.TryGet(out _instrument);
            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            if (GameServices.Registry.TryGet(out _anchor)) _anchor.Moved += ApplyPose; // sizes, slides and distance
            ApplyPose();
            ShowBarCount();
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (_anchor != null) _anchor.Moved -= ApplyPose;
        }

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;

            _visible = visible;
            _canvas.enabled = visible;
            _sinceRefresh = float.MaxValue;
        }

        void Update()
        {
            if (!_visible || _reactive == null || _reactive.Channels == null) return;

            _sinceRefresh += Time.unscaledDeltaTime;
            if (_sinceRefresh < 1f / Mathf.Max(1f, _config.ResonadorRefreshHz)) return;

            _sinceRefresh = 0f;
            float[] channels = _reactive.Channels.Channels;
            for (int i = 0; i < MeterCount; i++)
            {
                float level = Mathf.Clamp01(channels[i]);
                _meters[i].fillAmount = level;
                int readout = ResonadorFormat.Readout(level);
                if (readout == _shown[i]) continue;

                _shown[i] = readout;
                _readouts[i].SetCharArray(_digits, 0, ResonadorFormat.Write(readout, _digits));
            }
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.DominantHand) ApplyPose();
            else if (field == SettingField.Range) ShowBarCount();
        }

        /// <summary>The looper stands on the dominant side (UI-08); the RESONADOR mirrors it on the other.</summary>
        void ApplyPose()
        {
            if (_anchor == null || _instrument == null) return;

            bool onLeft = _settings == null || _settings.DominantHand == Handedness.Right;
            float frameHalfWidth = (_anchor.TotalWidth + _instrument.FrameRailOverhang) * 0.5f;
            float panelWidth = _config.ResonadorSize.x * _config.ResonadorScale;
            Pose pose = SidePanelPose.Compute(frameHalfWidth, _anchor.SlideOffset, _anchor.Distance, onLeft ? -1f : 1f,
                panelWidth, _config.ResonadorEndGap, _config.ResonadorHeight, _config.ResonadorDepth, _config.ResonadorTilt);
            transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }

        void ShowBarCount()
        {
            RangePreset range = _settings != null ? _settings.Range : RangePreset.Standard;
            _header.SetText("CEIBA-07 · {0:0} CH", range.BarCount());
        }
    }
}
