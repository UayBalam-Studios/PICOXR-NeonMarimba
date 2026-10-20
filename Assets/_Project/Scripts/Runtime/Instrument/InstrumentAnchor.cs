using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Places the instrument in Camera Offset space (GM-03). Lives on XR Origin/Camera Offset/InstrumentAnchor; the
    /// Instrument child slides along local x. Raises <see cref="Moved"/> whenever the anchor or the Instrument moves.
    /// </summary>
    public sealed class InstrumentAnchor : MonoBehaviour
    {
        [SerializeField] PlacementConfig _config;
        [SerializeField] Transform _camera;
        [SerializeField] Transform _instrument;

        [Tooltip("Phase 1 placeholder frame legs (PH_InstrumentFrame), stretched from y = 0 down to the floor.")]
        [SerializeField] Transform[] _frameLegs = Array.Empty<Transform>();

        InstrumentPlacement _placement;
        float _playHeight = -1f;
        float _slideOffset;
        float _slideFrom;
        float _slideTo;
        float _slideElapsed = -1f;
        float _stableTime;
        bool _placed;

        public event Action Moved;

        public float PlayHeight => _playHeight;
        public float SlideOffset => _slideOffset;
        public bool IsPlaced => _placed;

        /// <summary>Instrument TotalWidth; the Phase 1 placeholder until InstrumentLayout exists (Phase 2).</summary>
        public float TotalWidth => _config.PlaceholderWidth;

        public float OctaveWidth => _config.PlaceholderOctaveWidth;

        void Awake()
        {
            _placement = new InstrumentPlacement(_config);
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

        /// <summary>Re-centers the anchor in front of the camera (stick click, system recenter). SlideOffset is kept.</summary>
        public void PlaceInFront()
        {
            if (_playHeight < 0f) return; // first placement still pending

            Vector3 cameraPos = _camera.localPosition;
            float yaw = _camera.localEulerAngles.y;
            Pose pose = InstrumentPlacement.AnchorPose(cameraPos, yaw, _config.DistanceDefault, _playHeight);
            transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
            _placed = true;
            Moved?.Invoke();
        }

        /// <summary>Height nudge: ±HeightNudgeStep, clamped.</summary>
        public void NudgeHeight(int sign)
        {
            if (!_placed) return;

            SetPlayHeight(_playHeight + Mathf.Sign(sign) * _config.HeightNudgeStep);
        }

        /// <summary>Slide one octave (sign +1: toward higher notes), eased over SlideEaseSeconds.</summary>
        public void Slide(int sign)
        {
            if (!_placed) return;

            float target = _placement.SlideStep(_slideElapsed >= 0f ? _slideTo : _slideOffset, sign, TotalWidth, OctaveWidth);
            _slideFrom = _slideOffset;
            _slideTo = target;
            _slideElapsed = 0f;
        }

        public void SetPlayHeight(float height)
        {
            _playHeight = _placement.ClampHeight(height);
            Vector3 position = transform.localPosition;
            position.y = _playHeight;
            transform.localPosition = position;
            UpdateFrameLegs();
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
                UpdateFrameLegs();
                Log.Info($"First-run PlayHeight {_playHeight:F3} m from eye height {_camera.localPosition.y:F3} m.");
            }

            PlaceInFront();
        }

        void StepSlide()
        {
            float duration = Mathf.Max(0.0001f, _config.SlideEaseSeconds);
            _slideElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_slideElapsed / duration);
            float eased = t * t * (3f - 2f * t); // ease-in-out
            _slideOffset = Mathf.Lerp(_slideFrom, _slideTo, eased);

            Vector3 local = _instrument.localPosition;
            local.x = -_slideOffset;
            _instrument.localPosition = local;

            if (t >= 1f) _slideElapsed = -1f;
            Moved?.Invoke();
        }

        void UpdateFrameLegs()
        {
            if (_playHeight <= 0f) return;

            foreach (Transform leg in _frameLegs)
            {
                if (leg == null) continue;

                Vector3 scale = leg.localScale;
                scale.y = _playHeight;
                leg.localScale = scale;

                Vector3 position = leg.localPosition;
                position.y = -_playHeight * 0.5f;
                leg.localPosition = position;
            }
        }
    }
}
