using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.XR;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>
    /// The looper's controller shortcuts (GM-26, 5.4): A = REC (right hand); X tap = UNDO, X held ClearHoldSeconds =
    /// CLEAR (left hand), through <see cref="TapHoldButton"/>. Only when the looper takes input (Play, not paused); a press
    /// that began while it didn't is ignored until released. <see cref="ClearProgress"/> fills the console's CLEAR.
    /// </summary>
    public sealed class LooperInputRouter : MonoBehaviour
    {
        [SerializeField] LooperConfig _config;
        [SerializeField] LooperService _looper;
        [SerializeField] InputActionReference _rec;
        [SerializeField] InputActionReference _undo;

        TapHoldButton _x;
        bool _waitRelease;

        /// <summary>0 → 1 while X is held toward CLEAR.</summary>
        public float ClearProgress => _x != null ? _x.Progress : 0f;

        void Awake()
        {
            _x = new TapHoldButton(_config.ClearHoldSeconds);
        }

        void OnEnable()
        {
            _undo?.action.Enable();
            if (_rec == null) return;

            _rec.action.performed += OnRec;
            _rec.action.Enable();
        }

        void OnDisable()
        {
            if (_rec != null) _rec.action.performed -= OnRec;
        }

        void Update()
        {
            if (_undo == null) return;

            bool pressed = _undo.action.IsPressed();
            if (!_looper.InputActive)
            {
                _x.Reset();
                _waitRelease = pressed;
                return;
            }

            if (_waitRelease)
            {
                _waitRelease = pressed;
                return;
            }

            switch (_x.Update(pressed, Time.unscaledDeltaTime))
            {
                case TapHoldResult.Tap:
                    _looper.Undo(Hand.Left);
                    break;
                case TapHoldResult.Hold:
                    _looper.Clear(Hand.Left);
                    break;
            }
        }

        void OnRec(InputAction.CallbackContext context) => _looper.Rec(Hand.Right);
    }
}
