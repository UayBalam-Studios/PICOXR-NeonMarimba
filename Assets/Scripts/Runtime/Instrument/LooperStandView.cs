using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.UI;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// The looper console's stand (GM-11b, UI-08): a kit module standing on the floor under the console, StandBehind
    /// behind its center and turned with it (SidePanelPose.StandUnder of the console's pose beside the player on the
    /// dominant side), its post stretched from the floor to the bracket. A child of the InstrumentAnchor; it follows the
    /// distance and play height (anchor Moved) and handedness, and shows whenever the instrument does.
    /// </summary>
    public sealed class LooperStandView : MonoBehaviour
    {
        [SerializeField] MarimbaVisualConfig _visual;
        [Tooltip("The console's pose (UI-08), which the stand stands under.")]
        [SerializeField] UIConfig _ui;
        [SerializeField] MarimbaKit _kit;
        [SerializeField] InstrumentView _view;
        [SerializeField] MeshFilter _filter;
        [SerializeField] MeshRenderer _renderer;

        KitModule _module;
        MeshData _data;
        Mesh _mesh;
        InstrumentAnchor _anchor;
        SettingsModel _settings;
        float _builtLength = -1f;

        void Awake()
        {
            _module = new KitModule(_kit.Find("LooperStand"));
            _data = new MeshData(1024);
            _mesh = new Mesh { name = "NM_LooperStand" };
            _filter.sharedMesh = _mesh;
            _renderer.enabled = false;
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            if (GameServices.Registry.TryGet(out _anchor)) _anchor.Moved += ApplyPose;
            ApplyPose();
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (_anchor != null) _anchor.Moved -= ApplyPose;
            Destroy(_mesh);
        }

        void LateUpdate()
        {
            bool visible = _view.IsVisible;
            if (_renderer.enabled != visible) _renderer.enabled = visible;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.DominantHand) ApplyPose();
        }

        void ApplyPose()
        {
            if (_anchor == null || _anchor.PlayHeight <= 0f) return;

            bool onRight = _settings == null || _settings.DominantHand == Handedness.Right;
            float floorY = -_anchor.PlayHeight;
            Pose console = SidePanelPose.BesidePlayer(_anchor.Distance, onRight ? 1f : -1f, _ui.LooperSize * _ui.LooperScale,
                _ui.LooperRadius, _ui.LooperFrontClear, _ui.LooperHeight, _ui.LooperTilt);
            Pose pose = SidePanelPose.StandUnder(console, floorY, _visual.StandBehind);
            transform.SetLocalPositionAndRotation(pose.position, pose.rotation);

            // The post reaches from the floor to the bracket's height above the naturals' top.
            float length = _visual.StandHeight - floorY;
            if (Mathf.Abs(length - _builtLength) < 0.0005f) return;

            _builtLength = length;
            _data.Clear();
            KitPlacement placement = KitPlacement.At(Matrix4x4.identity);
            placement.Length = length;
            _module.AppendTo(_data, placement);
            _data.ApplyTo(_mesh);
        }
    }
}
