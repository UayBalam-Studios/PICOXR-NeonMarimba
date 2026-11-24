using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Development builds only (GM-17, 5.4): holding both grips and both triggers for DevForceSurgeHoldSeconds forces a
    /// Surge (both grips alone did until 2026-11-24, when a held grip became how a mallet slides, GM-05b). Disabled in
    /// release builds.
    /// </summary>
    public sealed class DebugInputRouter : MonoBehaviour
    {
        [SerializeField] DebugConfig _config;
        [SerializeField] InputActionReference _gripLeft;
        [SerializeField] InputActionReference _gripRight;
        [SerializeField] InputActionReference _triggerLeft;
        [SerializeField] InputActionReference _triggerRight;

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
            _triggerLeft?.action.Enable();
            _triggerRight?.action.Enable();
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _globals);
        }

        void Update()
        {
            if (_globals == null) return;

            if (!Held(_gripLeft) || !Held(_gripRight) || !Held(_triggerLeft) || !Held(_triggerRight))
            {
                _held = 0f;
                _fired = false;
                return;
            }

            _held += Time.unscaledDeltaTime;
            if (_fired || _held < _config.DevForceSurgeHoldSeconds) return;

            _fired = true;
            _globals.Surge.Force();
            Log.Info("Dev: Surge forced (both grips and triggers).");
        }

        static bool Held(InputActionReference button) => button != null && button.action.IsPressed();
    }
}
