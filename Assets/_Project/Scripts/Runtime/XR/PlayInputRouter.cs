using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Left stick → StickFlick → InstrumentAnchor (slide left/right, height up/down); stick click re-centers
    /// (GM-03, XR-04). Ignored while paused.
    /// </summary>
    public sealed class PlayInputRouter : MonoBehaviour
    {
        [SerializeField] PlacementConfig _config;
        [SerializeField] InputActionReference _leftStick;
        [SerializeField] InputActionReference _recenterInstrument;

        StickFlick _flick;
        SessionState _state;
        InstrumentAnchor _anchor;

        void Awake()
        {
            _flick = new StickFlick(_config.FlickThreshold, _config.FlickRearm);
        }

        void Start()
        {
            _state = GameServices.Registry.Get<SessionState>();
            _anchor = GameServices.Registry.Get<InstrumentAnchor>();
        }

        void OnEnable()
        {
            _leftStick?.action.Enable();
            if (_recenterInstrument == null) return;

            _recenterInstrument.action.performed += OnRecenter;
            _recenterInstrument.action.Enable();
        }

        void OnDisable()
        {
            if (_recenterInstrument != null) _recenterInstrument.action.performed -= OnRecenter;
        }

        void Update()
        {
            if (_anchor == null || _leftStick == null) return;

            FlickDirection flick = _flick.Update(_leftStick.action.ReadValue<Vector2>());
            if (flick == FlickDirection.None || _state.IsPaused) return;

            switch (flick)
            {
                case FlickDirection.Left:
                    _anchor.Slide(-1);
                    break;
                case FlickDirection.Right:
                    _anchor.Slide(+1);
                    break;
                case FlickDirection.Up:
                    _anchor.NudgeHeight(+1);
                    break;
                case FlickDirection.Down:
                    _anchor.NudgeHeight(-1);
                    break;
            }
        }

        void OnRecenter(InputAction.CallbackContext context)
        {
            if (_state != null && !_state.IsPaused) _anchor?.PlaceInFront();
        }
    }
}
