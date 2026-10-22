using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>Left Menu toggles the user pause; resuming goes through SessionState.Resume() (XR-09).</summary>
    public sealed class PauseInputRouter : MonoBehaviour
    {
        [SerializeField] InputActionReference _pause;

        SessionState _state;

        void Start()
        {
            _state = GameServices.Registry.Get<SessionState>();
        }

        void OnEnable()
        {
            if (_pause == null) return;

            _pause.action.performed += OnPause;
            _pause.action.Enable();
        }

        void OnDisable()
        {
            if (_pause == null) return;

            _pause.action.performed -= OnPause;
        }

        void OnPause(InputAction.CallbackContext context) => _state?.ToggleUserMenu();
    }
}
