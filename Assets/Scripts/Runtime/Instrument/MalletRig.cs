using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// One mallet on one controller (GM-04, XR-13). Exposes the head and grip world poses from <see cref="MalletModel"/>,
    /// hides the mallet while the controller is untracked, keeps the XRPokeInteractor attach transform on the mallet
    /// tip, and draws the visual clamp from <see cref="MalletVisualSolver"/>. The mallet angle follows the saved
    /// setting (UI-06).
    /// </summary>
    public sealed class MalletRig : MonoBehaviour
    {
        const int PositionTracked = 1; // UnityEngine.XR.InputTrackingState.Position

        [SerializeField] StrikeConfig _config;
        [SerializeField] Hand _hand;

        [Tooltip("The controller's TrackedPoseDriver; its tracking-state input decides IsTracked.")]
        [SerializeField] TrackedPoseDriver _poseDriver;

        [Tooltip("Visual mallet root, a child of this controller; it pivots about the grip.")]
        [SerializeField] Transform _malletPivot;

        [SerializeField] Transform _shaft;
        [SerializeField] Transform _head;

        [Tooltip("The XRPokeInteractor's attach transform; moved to the mallet tip.")]
        [SerializeField] Transform _pokeAttach;

        MalletModel _model;
        SettingsModel _settings;
        bool _lifted;

        public Hand Hand => _hand;

        public bool IsTracked { get; private set; }

        public Vector3 HeadWorld => transform.TransformPoint(_model.HeadCenter);

        public Vector3 GripWorld => transform.TransformPoint(_model.ShaftOrigin);

        /// <summary>The controller's right: the visual clamp's axis only when the shaft points straight down.</summary>
        public Vector3 SidewaysWorld => transform.right;

        /// <summary>Mallet angle in degrees (Options, Phase 6). Positive pitches the head down.</summary>
        public float AngleDegrees
        {
            get => _model.AngleDegrees;
            set
            {
                _model.AngleDegrees = value;
                ApplyGeometry();
            }
        }

        void Awake()
        {
            _model = new MalletModel(_config);
            if (GameServices.Registry.TryGet(out _settings))
            {
                _model.AngleDegrees = _settings.MalletAngleDeg;
                _settings.Changed += OnSettingChanged;
            }

            ApplyGeometry();
            SetVisible(false);
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.MalletAngle) AngleDegrees = _settings.MalletAngleDeg;
        }

        void Update()
        {
            bool tracked = ReadTracked();
            if (tracked == IsTracked) return;

            IsTracked = tracked;
            SetVisible(tracked);
        }

        /// <summary>
        /// The visual clamp (<see cref="MalletLift"/>, in world space): the mallet turned by <paramref name="turn"/> about
        /// the grip and moved by <paramref name="shift"/> along its length. Set every frame it applies: the controller
        /// keeps moving under it.
        /// </summary>
        public void SetVisualLift(Quaternion turn, Vector3 shift)
        {
            _lifted = true;
            _malletPivot.SetPositionAndRotation(
                transform.TransformPoint(_model.ShaftOrigin) + shift,
                turn * transform.rotation * Quaternion.Euler(_model.AngleDegrees, 0f, 0f));
        }

        /// <summary>Back to the tracked pose.</summary>
        public void ClearVisualLift()
        {
            if (!_lifted) return;

            _lifted = false;
            _malletPivot.localPosition = _model.ShaftOrigin;
            _malletPivot.localRotation = Quaternion.Euler(_model.AngleDegrees, 0f, 0f);
        }

        void ApplyGeometry()
        {
            _lifted = false;
            _malletPivot.localPosition = _model.ShaftOrigin;
            _malletPivot.localRotation = Quaternion.Euler(_model.AngleDegrees, 0f, 0f);
            _shaft.localPosition = Vector3.zero;
            _shaft.localRotation = Quaternion.identity;
            _head.localPosition = new Vector3(0f, 0f, _config.ShaftLength);
            _head.localRotation = Quaternion.identity;

            // XR-13: the poke point sits on the tip and pokes along the shaft. Its parents are fixed relative to the
            // controller, so setting the world pose once keeps it on the tip.
            if (_pokeAttach == null) return;

            _pokeAttach.SetPositionAndRotation(
                transform.TransformPoint(_model.Tip),
                transform.rotation * Quaternion.LookRotation(_model.Direction, Vector3.up));
        }

        /// <summary>Mirrors TrackedPoseDriver: the tracking-state input when bound, else whether position is bound.</summary>
        bool ReadTracked()
        {
            if (_poseDriver == null) return false;

            InputAction state = _poseDriver.trackingStateInput.action;
            if (state != null && state.enabled && state.controls.Count > 0)
            {
                return (state.ReadValue<int>() & PositionTracked) != 0;
            }

            InputAction position = _poseDriver.positionInput.action;
            return position != null && position.enabled && position.controls.Count > 0;
        }

        void SetVisible(bool visible)
        {
            if (_malletPivot.gameObject.activeSelf != visible) _malletPivot.gameObject.SetActive(visible);
        }
    }
}
