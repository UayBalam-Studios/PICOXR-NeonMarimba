using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Left Menu toggles the user pause; resuming goes through SessionState.Resume() (XR-09). Each opening counts toward the
    /// menu hint (UI-16: ProgressService.MenuOpens).
    /// </summary>
    public sealed class PauseInputRouter : MonoBehaviour
    {
        [SerializeField] InputActionReference _pause;

        SessionState _state;
        ProgressService _progress;

        void Start()
        {
            _state = GameServices.Registry.Get<SessionState>();
            GameServices.Registry.TryGet(out _progress);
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

        void OnPause(InputAction.CallbackContext context)
        {
            if (_state != null && _state.ToggleUserMenu()) _progress?.RecordMenuOpen();
        }
    }
}
