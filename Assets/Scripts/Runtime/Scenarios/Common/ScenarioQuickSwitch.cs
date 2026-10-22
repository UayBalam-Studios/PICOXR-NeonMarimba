using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Quick switch (GM-25, 5.4): hold B (next) or Y (previous) for QuickSwitchHoldSeconds; a tap does nothing. Plays
    /// the QuickSwitch haptic on the pressing hand when a switch starts. Only in Play, ignored while paused, and idle
    /// while fewer than two worlds are in the build (PRD v2.0 ships one).
    /// </summary>
    public sealed class ScenarioQuickSwitch : MonoBehaviour
    {
        [SerializeField] ComfortConfig _comfort;
        [SerializeField] FeedbackConfig _feedback;
        [SerializeField] InputActionReference _previous;
        [SerializeField] InputActionReference _next;

        HoldButton _previousHold;
        HoldButton _nextHold;
        ScenarioService _service;
        HapticsService _haptics;
        SessionState _session;
        GameFlow _flow;

        void Awake()
        {
            _previousHold = new HoldButton(_comfort.QuickSwitchHoldSeconds);
            _nextHold = new HoldButton(_comfort.QuickSwitchHoldSeconds);
        }

        void OnEnable()
        {
            _previous.action.Enable();
            _next.action.Enable();
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _service);
            GameServices.Registry.TryGet(out _haptics);
            GameServices.Registry.TryGet(out _session);
            GameServices.Registry.TryGet(out _flow);
        }

        void Update()
        {
            if (_service == null || _service.Switcher.Available.Count < 2) return;

            bool active = (_session == null || !_session.IsPaused) && (_flow == null || _flow.AllowsPlayInput);
            float dt = Time.unscaledDeltaTime;

            if (_previousHold.Update(active && _previous.action.IsPressed(), dt) && _service.Previous())
            {
                _haptics?.Play(_feedback.QuickSwitch, Hand.Left);
            }

            if (_nextHold.Update(active && _next.action.IsPressed(), dt) && _service.Next())
            {
                _haptics?.Play(_feedback.QuickSwitch, Hand.Right);
            }
        }
    }
}
