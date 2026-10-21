using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Height calibration (UI-03): "Hold both mallets where you want the bars, then hold A." A ghost plane at the GM-03
    /// distance follows the tracked mallet heads live; holding A for CalibrateHoldSeconds fills the ring and sets
    /// PlayHeight = mean head-center height − HeadRadius (clamped), plays the Calibrated haptic and shows the notice.
    /// "Use my height" sets the automatic GM-03 height; "Done" is enabled once a height is set. Heights are in Camera
    /// Offset space, where the instrument anchor lives.
    /// </summary>
    public sealed class CalibrationPanelView : PanelView
    {
        [SerializeField] InputActionReference _hold;
        [SerializeField] UiButton _useMyHeight;
        [SerializeField] UiButton _done;
        [SerializeField] Image _holdRing;
        [SerializeField] TMP_Text _heightText;
        [SerializeField] Transform _ghost;
        [SerializeField] Renderer _ghostRenderer;

        CalibrationModel _model;
        InstrumentPlacement _placementMath;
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

        protected override void Awake()
        {
            base.Awake();
            _useMyHeight.onClick.AddListener(OnUseMyHeight);
            _done.onClick.AddListener(OnDone);
            _ghostRenderer.enabled = false;
        }

        void Start()
        {
            ServiceRegistry registry = GameServices.Registry;
            registry.TryGet(out _placement);
            registry.TryGet(out _strike);
            registry.TryGet(out _feedback);
            registry.TryGet(out _settings);
            registry.TryGet(out _flow);
            registry.TryGet(out _session);
            registry.TryGet(out _origin);
            registry.TryGet(out _instrument);
            registry.TryGet(out _anchor);
            registry.TryGet(out _haptics);
            registry.TryGet(out _notices);
            if (_placement == null || _strike == null) return;

            _placementMath = new InstrumentPlacement(_placement);
            _model = new CalibrationModel(_placement.CalibrateHoldSeconds, _strike.HeadRadius, _placement.HeightMin, _placement.HeightMax);
        }

        void OnEnable() => _hold.action.Enable();

        protected override void OnShown()
        {
            _model?.Reset();
            _holdRing.fillAmount = 0f;
            RefreshHeight();
        }

        protected override void OnHidden()
        {
            _ghostRenderer.enabled = false;
            _holdRing.fillAmount = 0f;
        }

        void Update()
        {
            if (!IsVisible || _model == null || _origin == null) return;

            if (_session != null && _session.IsPaused)
            {
                _ghostRenderer.enabled = false;
                return;
            }

            bool tracked = MeanHeadHeight(out float meanY);
            if (_model.Tick(_hold.action.IsPressed(), tracked, meanY, Time.unscaledDeltaTime)) Calibrate(_model.Height);
            _holdRing.fillAmount = _model.Progress01;
            UpdateGhost(tracked, meanY);
        }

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

        /// <summary>The ghost plane lies where the bars would go: GM-03 distance ahead, at the live height.</summary>
        void UpdateGhost(bool tracked, float meanY)
        {
            _ghostRenderer.enabled = tracked;
            if (!tracked) return;

            Transform camera = _origin.Camera.transform;
            Transform offset = _origin.CameraFloorOffsetObject.transform;
            float height = _placementMath.ClampHeight(meanY - _strike.HeadRadius);
            Pose pose = InstrumentPlacement.AnchorPose(camera.localPosition, camera.localEulerAngles.y, _settings.Distance, height);
            _ghost.SetPositionAndRotation(offset.TransformPoint(pose.position), offset.rotation * pose.rotation);
        }

        void Calibrate(float height)
        {
            _settings.PlayHeight = height;
            _anchor?.PlaceInFront();
            _haptics?.PlayBoth(_feedback.Calibrated);
            _notices?.Post(NoticeKind.Calibrated);
            RefreshHeight();
        }

        void OnUseMyHeight()
        {
            if (_origin == null || _placementMath == null) return;

            Calibrate(_placementMath.DefaultHeight(_origin.Camera.transform.localPosition.y));
        }

        void OnDone() => _flow?.CompleteCalibration();

        void RefreshHeight()
        {
            bool hasHeight = _settings != null && _settings.HasPlayHeight;
            _done.interactable = hasHeight;
            if (hasHeight) _heightText.SetText("Height {0:2} m", _settings.PlayHeight);
            else _heightText.SetText("Height not set");
        }
    }
}
