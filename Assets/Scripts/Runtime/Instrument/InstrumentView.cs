using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Builds the instrument meshes from the marimba kit (GM-02, GM-11b, GM-28): bars, hardware (resonators and frame),
    /// lights (frieze, emblem, display, status LEDs, LED strip) and the note labels. All are built at boot in the saved
    /// range and on a range change; the hardware is also rebuilt when PlayHeight changes, because the legs reach the
    /// tracking floor and the resonators are clipped above it; the labels are rebuilt when the label mode changes. The
    /// renderers stay hidden until the anchor's first placement, and while hidden by the panel router (Safety, height
    /// setup).
    /// </summary>
    public sealed class InstrumentView : MonoBehaviour
    {
        // Floor used before the first placement (the instrument is hidden until then).
        const float UnplacedFloorY = -1f;

        [SerializeField] InstrumentConfig _config;
        [SerializeField] MarimbaVisualConfig _visual;
        [SerializeField] MarimbaKit _kit;
        [SerializeField] InstrumentAnchor _anchor;

        [Tooltip("Bars (Marimba_Wood).")]
        [SerializeField] MeshFilter _bars;

        [Tooltip("Resonators and frame (Marimba_Hardware).")]
        [SerializeField] MeshFilter _resonatorsFrame;

        [Tooltip("Frieze, emblem, display, status LEDs and LED strip (Marimba_Emissive).")]
        [SerializeField] MeshFilter _lights;

        [Tooltip("Note labels (GM-28): one quad per bar, drawn with NM_BarLabels.")]
        [SerializeField] MeshFilter _labels;

        InstrumentMeshBuilder _builder;
        MeshData _data;
        Mesh _barsMesh;
        Mesh _hardwareMesh;
        Mesh _lightsMesh;
        Mesh _labelsMesh;
        MeshRenderer _barsRenderer;
        MeshRenderer _hardwareRenderer;
        MeshRenderer _lightsRenderer;
        MeshRenderer _labelsRenderer;
        SettingsModel _settings;
        LocalizationService _localization;
        NoteLabelMode _labelMode;
        float _builtFloorY = float.NaN;
        bool _hidden;
        bool _visible;

        /// <summary>Raised after a range change, once the meshes are rebuilt.</summary>
        public event Action<InstrumentLayout> RangeChanged;

        public InstrumentLayout Layout { get; private set; }

        public bool IsHidden => _hidden;

        /// <summary>Whether the instrument is drawn (placed and not hidden); the looper stand follows it.</summary>
        public bool IsVisible => _visible;

        /// <summary>The frame's lines on the current layout.</summary>
        public MarimbaFrame Frame => MarimbaFrame.Of(Layout, _config, _visual);

        void Awake()
        {
            _builder = new InstrumentMeshBuilder(_config, _visual, new MarimbaKitModules(_kit));
            _data = new MeshData(32768);
            _barsMesh = new Mesh { name = "NM_Bars" };
            _hardwareMesh = new Mesh { name = "NM_Hardware" };
            _lightsMesh = new Mesh { name = "NM_Lights" };
            _labelsMesh = new Mesh { name = "NM_BarLabels" };
            _bars.sharedMesh = _barsMesh;
            _resonatorsFrame.sharedMesh = _hardwareMesh;
            _lights.sharedMesh = _lightsMesh;
            _labels.sharedMesh = _labelsMesh;
            _barsRenderer = _bars.GetComponent<MeshRenderer>();
            _hardwareRenderer = _resonatorsFrame.GetComponent<MeshRenderer>();
            _lightsRenderer = _lights.GetComponent<MeshRenderer>();
            _labelsRenderer = _labels.GetComponent<MeshRenderer>();
            SetRenderersVisible(false);

            RangePreset range = _config.RangeDefault;
            _labelMode = _config.NoteLabelsDefault;
            if (GameServices.Registry.TryGet(out _settings))
            {
                range = _settings.Range;
                _labelMode = _settings.NoteLabels;
                _settings.Changed += OnSettingChanged;
            }

            if (GameServices.Registry.TryGet(out _localization)) _localization.Changed += OnLanguageChanged;

            // Built in Awake so every other component can read Layout in Start.
            Build(range);
        }

        void OnEnable()
        {
            _anchor.Moved += OnAnchorMoved;
        }

        void OnDisable()
        {
            _anchor.Moved -= OnAnchorMoved;
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
            Destroy(_barsMesh);
            Destroy(_hardwareMesh);
            Destroy(_lightsMesh);
            Destroy(_labelsMesh);
        }

        /// <summary>Switches the range (Options): rebuilds the layout and meshes and raises RangeChanged.</summary>
        public void SetRange(RangePreset preset)
        {
            if (Layout != null && Layout.Preset == preset) return;

            Build(preset);
            RangeChanged?.Invoke(Layout);
            _anchor.OnLayoutChanged();
        }

        /// <summary>Hides the instrument (Safety, height setup: UI-03); it shows again once placed and not hidden.</summary>
        public void SetHidden(bool hidden)
        {
            _hidden = hidden;
            SetRenderersVisible(!hidden && _anchor.IsPlaced);
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.Range)
            {
                SetRange(_settings.Range);
            }
            else if (field == SettingField.NoteLabels)
            {
                _labelMode = _settings.NoteLabels;
                BuildLabels();
            }
        }

        /// <summary>UI-18: B's solfège label is "Si" in Spanish and Chinese.</summary>
        void OnLanguageChanged(GameLanguage language)
        {
            if (_labelMode == NoteLabelMode.Solfege) BuildLabels();
        }

        void Build(RangePreset preset)
        {
            Layout = InstrumentLayout.Build(_config, preset);

            _builder.BuildBars(Layout, _data);
            _data.ApplyTo(_barsMesh);
            BuildHardware(CurrentFloorY());
            _builder.BuildLights(Layout, _data);
            _data.ApplyTo(_lightsMesh);
            BuildLabels();
        }

        void BuildHardware(float floorY)
        {
            _builder.BuildHardware(Layout, floorY, _data);
            _data.ApplyTo(_hardwareMesh);
            _builtFloorY = floorY;
        }

        void BuildLabels()
        {
            BarLabelMeshBuilder.Build(Layout, _labelMode, _config, _data, Languages.SolfegeSi(_localization.LanguageOrEnglish()));
            _data.ApplyTo(_labelsMesh);
            _labelsRenderer.enabled = _visible && _labelMode != NoteLabelMode.Off;
        }

        void OnAnchorMoved()
        {
            if (!_anchor.IsPlaced) return;

            float floorY = CurrentFloorY();
            if (!(Mathf.Abs(floorY - _builtFloorY) < 0.0005f)) BuildHardware(floorY);
            if (!_hidden && !_visible) SetRenderersVisible(true);
        }

        /// <summary>The tracking floor in instrument space: the anchor sits at PlayHeight in Camera Offset space.</summary>
        float CurrentFloorY() => _anchor != null && _anchor.PlayHeight > 0f ? -_anchor.PlayHeight : UnplacedFloorY;

        void SetRenderersVisible(bool visible)
        {
            _visible = visible;
            _barsRenderer.enabled = visible;
            _hardwareRenderer.enabled = visible;
            _lightsRenderer.enabled = visible;
            _labelsRenderer.enabled = visible && _labelMode != NoteLabelMode.Off;
        }
    }
}
