using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Builds the instrument meshes (GM-02, GM-11, GM-28): bars, resonators + frame, and the note labels. All are built
    /// at boot in the saved range and on a range change; resonators + frame are also rebuilt when PlayHeight changes,
    /// because the legs reach the tracking floor and the resonators are clipped above it; the labels are rebuilt when
    /// the label mode changes. The renderers stay hidden until the anchor's first placement, and while hidden by the
    /// panel router (Safety, Calibrate).
    /// </summary>
    public sealed class InstrumentView : MonoBehaviour
    {
        // Floor used before the first placement (the instrument is hidden until then).
        const float UnplacedFloorY = -1f;

        [SerializeField] InstrumentConfig _config;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] MeshFilter _bars;
        [SerializeField] MeshFilter _resonatorsFrame;

        [Tooltip("Note labels (GM-28): one quad per bar, drawn with NM_BarLabels.")]
        [SerializeField] MeshFilter _labels;

        InstrumentMeshBuilder _builder;
        MeshData _data;
        Mesh _barsMesh;
        Mesh _resonatorsFrameMesh;
        Mesh _labelsMesh;
        MeshRenderer _barsRenderer;
        MeshRenderer _resonatorsFrameRenderer;
        MeshRenderer _labelsRenderer;
        SettingsModel _settings;
        NoteLabelMode _labelMode;
        float _builtFloorY = float.NaN;
        bool _hidden;
        bool _visible;

        /// <summary>Raised after a range change, once the meshes are rebuilt.</summary>
        public event Action<InstrumentLayout> RangeChanged;

        public InstrumentLayout Layout { get; private set; }

        public bool IsHidden => _hidden;

        void Awake()
        {
            _builder = new InstrumentMeshBuilder(_config);
            _data = new MeshData(4096);
            _barsMesh = new Mesh { name = "NM_Bars" };
            _resonatorsFrameMesh = new Mesh { name = "NM_ResonatorsFrame" };
            _labelsMesh = new Mesh { name = "NM_BarLabels" };
            _bars.sharedMesh = _barsMesh;
            _resonatorsFrame.sharedMesh = _resonatorsFrameMesh;
            _labels.sharedMesh = _labelsMesh;
            _barsRenderer = _bars.GetComponent<MeshRenderer>();
            _resonatorsFrameRenderer = _resonatorsFrame.GetComponent<MeshRenderer>();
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
            Destroy(_barsMesh);
            Destroy(_resonatorsFrameMesh);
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

        /// <summary>Hides the instrument (Safety, Calibrate: UI-03); it shows again once placed and not hidden.</summary>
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

        void Build(RangePreset preset)
        {
            Layout = InstrumentLayout.Build(_config, preset);

            _builder.BuildBars(Layout, _data);
            _data.ApplyTo(_barsMesh);
            BuildResonatorsAndFrame(CurrentFloorY());
            BuildLabels();
        }

        void BuildResonatorsAndFrame(float floorY)
        {
            _builder.BuildResonatorsAndFrame(Layout, floorY, _data);
            _data.ApplyTo(_resonatorsFrameMesh);
            _builtFloorY = floorY;
        }

        void BuildLabels()
        {
            BarLabelMeshBuilder.Build(Layout, _labelMode, _config, _data);
            _data.ApplyTo(_labelsMesh);
            _labelsRenderer.enabled = _visible && _labelMode != NoteLabelMode.Off;
        }

        void OnAnchorMoved()
        {
            if (!_anchor.IsPlaced) return;

            float floorY = CurrentFloorY();
            if (!(Mathf.Abs(floorY - _builtFloorY) < 0.0005f)) BuildResonatorsAndFrame(floorY);
            if (!_hidden && !_visible) SetRenderersVisible(true);
        }

        /// <summary>The tracking floor in instrument space: the anchor sits at PlayHeight in Camera Offset space.</summary>
        float CurrentFloorY() => _anchor != null && _anchor.PlayHeight > 0f ? -_anchor.PlayHeight : UnplacedFloorY;

        void SetRenderersVisible(bool visible)
        {
            _visible = visible;
            _barsRenderer.enabled = visible;
            _resonatorsFrameRenderer.enabled = visible;
            _labelsRenderer.enabled = visible && _labelMode != NoteLabelMode.Off;
        }
    }
}
