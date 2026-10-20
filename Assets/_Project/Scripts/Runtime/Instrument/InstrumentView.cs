using System;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Builds the instrument meshes (GM-02, GM-11): bars, and resonators + frame. Both are built at boot and on a
    /// range change; resonators + frame are also rebuilt when PlayHeight changes, because the legs reach the tracking
    /// floor and the resonators are clipped above it. The renderers stay hidden until the anchor's first placement.
    /// </summary>
    public sealed class InstrumentView : MonoBehaviour
    {
        // Floor used before the first placement (the instrument is hidden until then).
        const float UnplacedFloorY = -1f;

        [SerializeField] InstrumentConfig _config;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] MeshFilter _bars;
        [SerializeField] MeshFilter _resonatorsFrame;

        InstrumentMeshBuilder _builder;
        MeshData _data;
        Mesh _barsMesh;
        Mesh _resonatorsFrameMesh;
        MeshRenderer _barsRenderer;
        MeshRenderer _resonatorsFrameRenderer;
        float _builtFloorY = float.NaN;

        /// <summary>Raised after a range change, once the meshes are rebuilt.</summary>
        public event Action<InstrumentLayout> RangeChanged;

        public InstrumentLayout Layout { get; private set; }

        void Awake()
        {
            _builder = new InstrumentMeshBuilder(_config);
            _data = new MeshData(4096);
            _barsMesh = new Mesh { name = "NM_Bars" };
            _resonatorsFrameMesh = new Mesh { name = "NM_ResonatorsFrame" };
            _bars.sharedMesh = _barsMesh;
            _resonatorsFrame.sharedMesh = _resonatorsFrameMesh;
            _barsRenderer = _bars.GetComponent<MeshRenderer>();
            _resonatorsFrameRenderer = _resonatorsFrame.GetComponent<MeshRenderer>();
            SetRenderersVisible(false);

            // Built in Awake so every other component can read Layout in Start.
            Build(_config.RangeDefault);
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
            Destroy(_barsMesh);
            Destroy(_resonatorsFrameMesh);
        }

        /// <summary>Switches the range (Options, Phase 6): rebuilds the layout and meshes and raises RangeChanged.</summary>
        public void SetRange(RangePreset preset)
        {
            if (Layout != null && Layout.Preset == preset) return;

            Build(preset);
            RangeChanged?.Invoke(Layout);
            _anchor.OnLayoutChanged();
        }

        void Build(RangePreset preset)
        {
            Layout = InstrumentLayout.Build(_config, preset);

            _builder.BuildBars(Layout, _data);
            _data.ApplyTo(_barsMesh);
            BuildResonatorsAndFrame(CurrentFloorY());
        }

        void BuildResonatorsAndFrame(float floorY)
        {
            _builder.BuildResonatorsAndFrame(Layout, floorY, _data);
            _data.ApplyTo(_resonatorsFrameMesh);
            _builtFloorY = floorY;
        }

        void OnAnchorMoved()
        {
            if (!_anchor.IsPlaced) return;

            float floorY = CurrentFloorY();
            if (!(Mathf.Abs(floorY - _builtFloorY) < 0.0005f)) BuildResonatorsAndFrame(floorY);
            if (!_barsRenderer.enabled) SetRenderersVisible(true);
        }

        /// <summary>The tracking floor in instrument space: the anchor sits at PlayHeight in Camera Offset space.</summary>
        float CurrentFloorY() => _anchor != null && _anchor.PlayHeight > 0f ? -_anchor.PlayHeight : UnplacedFloorY;

        void SetRenderersVisible(bool visible)
        {
            _barsRenderer.enabled = visible;
            _resonatorsFrameRenderer.enabled = visible;
        }
    }
}
