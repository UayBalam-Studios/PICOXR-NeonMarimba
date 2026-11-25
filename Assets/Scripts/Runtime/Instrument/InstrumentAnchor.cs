using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>A player adjustment of the instrument, for feedback (XR-11).</summary>
    public enum InstrumentAdjustment
    {
        Slide,
        HeightNudge,
        Recenter,
    }

    /// <summary>
    /// Places the instrument in Camera Offset space (GM-03). Lives on XR Origin/Camera Offset/InstrumentAnchor; the
    /// Instrument child slides along local x. Raises <see cref="Moved"/> whenever the anchor or the Instrument moves.
    /// PlayHeight and Distance follow the saved settings (§5.6): player changes (height nudges, calibration, Options)
    /// go through SettingsModel, and the anchor applies them in its Changed handler, so there is one write path.
    /// </summary>
    public sealed class InstrumentAnchor : MonoBehaviour
    {
        [SerializeField] PlacementConfig _config;
        [SerializeField] Transform _camera;
        [SerializeField] Transform _instrument;
        [SerializeField] InstrumentView _view;

        InstrumentPlacement _placement;
        SettingsModel _settings;
        float _distance;
        Vector3 _placedFloor;
        float _placedYaw;
        float _playHeight = -1f;
        float _slideOffset;
        float _slideFrom;
        float _slideTo;
        float _slideElapsed = -1f;
        float _stableTime;
        bool _placed;

        /// <summary>Any anchor or Instrument change; resamples the strike detector (GM-05).</summary>
        public event Action Moved;

        /// <summary>Player-driven slides, nudges and re-centers (not system recenters).</summary>
        public event Action<InstrumentAdjustment> Adjusted;

        public float PlayHeight => _playHeight;
        public float SlideOffset => _slideOffset;
        public bool IsPlaced => _placed;

        /// <summary>Where the slide is going (SlideOffset once it has eased there): its sign tells a slide's direction.</summary>
        public float SlideTarget => _slideElapsed >= 0f ? _slideTo : _slideOffset;

        /// <summary>Whether the marimba can slide at all at its size (GM-33's slide step is skipped otherwise).</summary>
        public bool CanSlide => _placement != null && _view != null && _view.Layout != null && _placement.MaxSlide(TotalWidth) > 0f;

        public float TotalWidth => _view.Layout.TotalWidth;

        public float OctaveWidth => _view.Layout.OctaveWidth;

        /// <summary>
        /// Where a world position falls across the instrument: 0 at the low (left) end, 1 at the high (right) end. Uses
        /// the bar's x in instrument space, so slides don't change it (one-shots aim toward the struck side, GM-20 – GM-24).
        /// </summary>
        public float LateralFraction(Vector3 worldPos)
        {
            float barX = transform.InverseTransformPoint(worldPos).x + _slideOffset;
            return TotalWidth > 0f ? Mathf.Clamp01(barX / TotalWidth + 0.5f) : 0.5f;
        }

        public float Distance => _distance;

        void Awake()
        {
            _placement = new InstrumentPlacement(_config);
            _distance = _config.DistanceDefault;
            if (!GameServices.Registry.TryGet(out _settings)) return;

            _distance = _settings.Distance;
            if (_settings.HasPlayHeight) _playHeight = _settings.PlayHeight;
            _settings.Changed += OnSettingChanged;
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<InstrumentAnchor>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out InstrumentAnchor current) && current == this)
            {
                GameServices.Registry.Unregister<InstrumentAnchor>();
            }
        }

        void Update()
        {
            if (!_placed) TryFirstPlacement();
            if (_slideElapsed >= 0f) StepSlide();
        }

        /// <summary>Re-centers the anchor in front of the camera (system recenter). SlideOffset is kept.</summary>
        public void PlaceInFront()
        {
            if (_playHeight < 0f) return; // first placement still pending

            Vector3 cameraPos = _camera.localPosition;
            _placedFloor = new Vector3(cameraPos.x, 0f, cameraPos.z);
            _placedYaw = _camera.localEulerAngles.y;
            ApplyPose();
            _placed = true;
            Moved?.Invoke();
        }

        void ApplyPose()
        {
            Pose pose = InstrumentPlacement.AnchorPose(_placedFloor, _placedYaw, _distance, _playHeight);
            transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }

        /// <summary>Player re-center (left stick click).</summary>
        public void Recenter()
        {
            if (!_placed) return;

            PlaceInFront();
            Adjusted?.Invoke(InstrumentAdjustment.Recenter);
        }

        /// <summary>Height nudge: ±HeightNudgeStep, clamped; saved as the player's PlayHeight.</summary>
        public void NudgeHeight(int sign)
        {
            if (!_placed) return;

            float before = _playHeight;
            SetPlayHeight(_playHeight + Mathf.Sign(sign) * _config.HeightNudgeStep);
            if (!Mathf.Approximately(before, _playHeight)) Adjusted?.Invoke(InstrumentAdjustment.HeightNudge);
        }

        /// <summary>
        /// Slide one octave, eased over SlideEaseSeconds. Sign +1 brings the higher notes to the player: the Instrument
        /// moves to their left (the left stick flicked left, PlayInputRouter).
        /// </summary>
        public void Slide(int sign)
        {
            if (!_placed) return;

            float current = _slideElapsed >= 0f ? _slideTo : _slideOffset;
            float target = _placement.SlideStep(current, sign, TotalWidth, OctaveWidth);
            if (Mathf.Approximately(target, current)) return; // at the clamp

            BeginSlide(target);
            Adjusted?.Invoke(InstrumentAdjustment.Slide);
        }

        /// <summary>Sets the player's PlayHeight: through SettingsModel when it exists (saved), else directly.</summary>
        public void SetPlayHeight(float height)
        {
            if (_settings != null) _settings.PlayHeight = height;
            else ApplyPlayHeight(height);
        }

        void ApplyPlayHeight(float height)
        {
            _playHeight = _placement.ClampHeight(height);
            Vector3 position = transform.localPosition;
            position.y = _playHeight;
            transform.localPosition = position;
            Moved?.Invoke();
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.PlayHeight)
            {
                if (_settings.HasPlayHeight && !Mathf.Approximately(_settings.PlayHeight, _playHeight)) ApplyPlayHeight(_settings.PlayHeight);
            }
            else if (field == SettingField.Distance)
            {
                _distance = _settings.Distance;
                if (!_placed) return;

                // Keep the last placement's floor point and yaw: only the distance changes.
                ApplyPose();
                Moved?.Invoke();
            }
        }

        /// <summary>Called by InstrumentView after a range change: keeps SlideOffset within the new clamp.</summary>
        public void OnLayoutChanged()
        {
            float clamped = _placement.ClampSlide(_slideElapsed >= 0f ? _slideTo : _slideOffset, TotalWidth);
            _slideElapsed = -1f;
            _slideOffset = clamped;
            ApplySlide();
            Moved?.Invoke();
        }

        void TryFirstPlacement()
        {
            if (_camera.localPosition.y <= _config.FirstHeightMinCameraY)
            {
                _stableTime = 0f;
                return;
            }

            _stableTime += Time.unscaledDeltaTime;
            if (_stableTime < _config.FirstHeightStableSeconds) return;

            if (_playHeight < 0f)
            {
                _playHeight = _placement.DefaultHeight(_camera.localPosition.y);
                Log.Info($"First-run PlayHeight {_playHeight:F3} m from eye height {_camera.localPosition.y:F3} m.");
            }

            PlaceInFront();
        }

        void BeginSlide(float target)
        {
            _slideFrom = _slideOffset;
            _slideTo = target;
            _slideElapsed = 0f;
        }

        void StepSlide()
        {
            float duration = Mathf.Max(0.0001f, _config.SlideEaseSeconds);
            _slideElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_slideElapsed / duration);
            float eased = t * t * (3f - 2f * t); // ease-in-out
            _slideOffset = Mathf.Lerp(_slideFrom, _slideTo, eased);
            ApplySlide();

            if (t >= 1f) _slideElapsed = -1f;
            Moved?.Invoke();
        }

        void ApplySlide()
        {
            Vector3 local = _instrument.localPosition;
            local.x = -_slideOffset;
            _instrument.localPosition = local;
        }
    }
}
