using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Left stick → StickFlick → InstrumentAnchor (the marimba slides the way the stick is flicked, height up/down);
    /// stick click re-centers (GM-03, XR-04). Only in Play, and ignored while paused.
    /// </summary>
    public sealed class PlayInputRouter : MonoBehaviour
    {
        [SerializeField] PlacementConfig _config;
        [SerializeField] InputActionReference _leftStick;
        [SerializeField] InputActionReference _recenterInstrument;

        StickFlick _flick;
        SessionState _state;
        InstrumentAnchor _anchor;
        GameFlow _flow;

        bool Active => _state != null && !_state.IsPaused && (_flow == null || _flow.AllowsPlayInput);

        void Awake()
        {
            _flick = new StickFlick(_config.FlickThreshold, _config.FlickRearm);
        }

        void Start()
        {
            _state = GameServices.Registry.Get<SessionState>();
            _anchor = GameServices.Registry.Get<InstrumentAnchor>();
            GameServices.Registry.TryGet(out _flow);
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
            if (flick == FlickDirection.None || !Active) return;

            switch (flick)
            {
                case FlickDirection.Left:
                case FlickDirection.Right:
                    _anchor.Slide(StickFlick.SlideSign(flick)); // the marimba moves the way the stick is flicked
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
            if (Active) _anchor?.Recenter();
        }
    }
}
