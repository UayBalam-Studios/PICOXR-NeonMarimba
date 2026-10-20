using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Development builds only (GM-17, 5.4): holding both grips for DevForceSurgeHoldSeconds forces a Surge. Disabled
    /// in release builds.
    /// </summary>
    public sealed class DebugInputRouter : MonoBehaviour
    {
        [SerializeField] DebugConfig _config;
        [SerializeField] InputActionReference _gripLeft;
        [SerializeField] InputActionReference _gripRight;

        ReactiveGlobals _globals;
        float _held;
        bool _fired;

        void Awake()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            enabled = false;
#endif
        }

        void OnEnable()
        {
            _gripLeft.action.Enable();
            _gripRight.action.Enable();
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _globals);
        }

        void Update()
        {
            if (_globals == null) return;

            if (!_gripLeft.action.IsPressed() || !_gripRight.action.IsPressed())
            {
                _held = 0f;
                _fired = false;
                return;
            }

            _held += Time.unscaledDeltaTime;
            if (_fired || _held < _config.DevForceSurgeHoldSeconds) return;

            _fired = true;
            _globals.Surge.Force();
            Log.Info("Dev: Surge forced (both grips).");
        }
    }
}
