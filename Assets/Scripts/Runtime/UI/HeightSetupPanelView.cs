using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The height setup (UI-03, mockup "Height setup"): "Set your playing height" with the size cards; dashed ghost
    /// outlines of the chosen size's bars follow the tracked mallet heads live, and a readout plate 0.8 m ahead shows
    /// "BAR HEIGHT 94 CM". Pulling either trigger while that hand's ray isn't on a UI target places the marimba there
    /// (<see cref="HeightSetupModel"/>), plays the Calibrated haptic and notice, and continues to Play. Heights are in
    /// Camera Offset space, where the instrument anchor lives.
    /// </summary>
    public sealed class HeightSetupPanelView : PanelView
    {
        [SerializeField] UIConfig _config;
        [SerializeField] UiSegmented _sizes;
        [SerializeField] InputActionReference _triggerLeft;
        [SerializeField] InputActionReference _triggerRight;

        [Header("Readout plate")]
        [SerializeField] Transform _plate;
        [SerializeField] Canvas _plateCanvas;
        [SerializeField, RuntimeText] TMP_Text _heightText;

        [Header("Ghost bars")]
        [SerializeField] Transform _ghost;
        [SerializeField] MeshFilter _ghostFilter;
        [SerializeField] Renderer _ghostRenderer;

        HeightSetupModel _model;
        InstrumentConfig _instrumentConfig;
        PlacementConfig _placement;
        StrikeConfig _strike;
        FeedbackConfig _feedback;
        SettingsModel _settings;
        GameFlow _flow;
        SessionState _session;
        XROrigin _origin;
        InstrumentController _instrument;
        InstrumentAnchor _anchor;
        HapticsService _haptics;
        NoticeView _notices;
        UiRayLineGate _rays;
        MeshData _ghostData;
        Mesh _ghostMesh;
        float _plateY;
        float _shownHeight = -1f;

        protected override void Awake()
        {
            base.Awake();
            _sizes.Changed += OnSize;
            _ghostData = new MeshData(4096);
            _ghostMesh = new Mesh { name = "NM_HeightGhost" };
            _ghostMesh.MarkDynamic();
            _ghostFilter.sharedMesh = _ghostMesh;
            SetWorldVisible(false);
        }

        void Start()
        {
            ServiceRegistry registry = GameServices.Registry;
            registry.TryGet(out _instrumentConfig);
            registry.TryGet(out _placement);
            registry.TryGet(out _strike);
            registry.TryGet(out _feedback);
            registry.TryGet(out _flow);
            registry.TryGet(out _session);
            registry.TryGet(out _origin);
            registry.TryGet(out _instrument);
            registry.TryGet(out _anchor);
            registry.TryGet(out _haptics);
            registry.TryGet(out _notices);
            registry.TryGet(out _rays);
            if (!registry.TryGet(out _settings) || _placement == null || _strike == null) return;

            _model = new HeightSetupModel(_settings, _strike.HeadRadius, _placement.HeightMin, _placement.HeightMax);
            _settings.Changed += OnSettingChanged;
            RebuildGhost();
        }

        void OnEnable()
        {
            _triggerLeft.action.Enable();
            _triggerRight.action.Enable();
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            Destroy(_ghostMesh);
        }

        protected override void OnShown()
        {
            if (_settings != null) _sizes.Select((int)_settings.Range, false);
            _shownHeight = -1f;
            _plateY = float.NaN;
        }

        protected override void OnHidden() => SetWorldVisible(false);

        void Update()
        {
            if (!IsVisible || _model == null || _origin == null) return;

            if (_session != null && _session.IsPaused)
            {
                SetWorldVisible(false);
                return;
            }

            bool tracked = MeanHeadHeight(out float meanY);
            SetWorldVisible(tracked);
            if (!tracked) return;

            float height = _model.HeightFor(meanY);
            PlaceGhost(height);
            PlacePlate(meanY);
            ShowHeight(height);

            bool left = _triggerLeft.action.WasPressedThisFrame();
            bool right = _triggerRight.action.WasPressedThisFrame();
            if (_model.TryPlace(left, RayOnUi(InteractorHandedness.Left), true, meanY) ||
                _model.TryPlace(right, RayOnUi(InteractorHandedness.Right), true, meanY))
            {
                Place();
            }
        }

        bool RayOnUi(InteractorHandedness hand) => _rays != null && _rays.IsOnUi(hand);

        /// <summary>The mean center height of the tracked mallet heads, in Camera Offset space.</summary>
        bool MeanHeadHeight(out float meanY)
        {
            meanY = 0f;
            if (_instrument == null) return false;

            Transform offset = _origin.CameraFloorOffsetObject.transform;
            int count = 0;
            float sum = 0f;
            if (_instrument.LeftMallet.IsTracked)
            {
                sum += offset.InverseTransformPoint(_instrument.LeftMallet.HeadWorld).y;
                count++;
            }

            if (_instrument.RightMallet.IsTracked)
            {
                sum += offset.InverseTransformPoint(_instrument.RightMallet.HeadWorld).y;
                count++;
            }

            if (count == 0) return false;

            meanY = sum / count;
            return true;
        }

        /// <summary>The ghost bars sit where the marimba would go: GM-03 distance ahead, at the live height.</summary>
        void PlaceGhost(float height)
        {
            Transform camera = _origin.Camera.transform;
            Transform offset = _origin.CameraFloorOffsetObject.transform;
            Pose pose = InstrumentPlacement.AnchorPose(camera.localPosition, camera.localEulerAngles.y, _settings.Distance, height);
            _ghost.SetPositionAndRotation(offset.TransformPoint(pose.position), offset.rotation * pose.rotation);
        }

        /// <summary>The plate stays on the panel's bearing, PlateDistance from the head, following the mallets' height smoothly.</summary>
        void PlacePlate(float meanY)
        {
            Transform offset = _origin.CameraFloorOffsetObject.transform;
            float targetY = offset.TransformPoint(new Vector3(0f, meanY, 0f)).y + _config.PlateAboveMallets;
            _plateY = float.IsNaN(_plateY) ? targetY : Mathf.Lerp(_plateY, targetY, 1f - Mathf.Exp(-_config.PlateFollowRate * Time.unscaledDeltaTime));

            Transform head = _origin.Camera.transform;
            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 position = head.position + yaw * Vector3.forward * _config.PlateDistance;
            position.y = _plateY;
            _plate.SetPositionAndRotation(position, yaw);
        }

        void ShowHeight(float height)
        {
            float centimeters = Mathf.Round(height * 100f);
            if (centimeters == _shownHeight) return;

            _shownHeight = centimeters;
            _heightText.SetText("{0:0} cm", centimeters);
        }

        void Place()
        {
            _anchor?.PlaceInFront();
            _haptics?.PlayBoth(_feedback.Calibrated);
            _notices?.Post(NoticeKind.Calibrated);
            _flow?.CompleteHeightSetup();
        }

        void OnSize(int index) => _model?.ChooseSize((RangePreset)index);

        void OnSettingChanged(SettingField field)
        {
            if (field != SettingField.Range) return;

            RebuildGhost();
            if (IsVisible) _sizes.Select((int)_settings.Range, false);
        }

        /// <summary>Rebuilds the outline for the current size (allocates; only when the size changes).</summary>
        void RebuildGhost()
        {
            if (_instrumentConfig == null) return;

            InstrumentLayout layout = InstrumentLayout.Build(_instrumentConfig, _settings.Range);
            HeightGhostBuilder.Build(layout, _config.GhostDash, _config.GhostGap, _config.GhostLineWidth, _ghostData);
            _ghostData.ApplyTo(_ghostMesh);
        }

        void SetWorldVisible(bool visible)
        {
            if (_ghostRenderer.enabled != visible) _ghostRenderer.enabled = visible;
            if (_plateCanvas.enabled != visible) _plateCanvas.enabled = visible;
        }
    }
}
