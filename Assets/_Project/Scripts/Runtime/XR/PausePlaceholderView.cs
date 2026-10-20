using TMPro;
using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// "PAUSED — press Menu to resume", placed yaw-only ahead of the camera while paused. Phase 6 replaces it
    /// with the pause menu.
    /// </summary>
    public sealed class PausePlaceholderView : MonoBehaviour
    {
        [SerializeField] Transform _camera;
        [SerializeField] TextMeshPro _label;
        [SerializeField] float _distance = 1.5f;

        SessionState _state;

        void Start()
        {
            _state = GameServices.Registry.Get<SessionState>();
            _state.Changed += OnChanged;
            Show(_state.IsPaused);
        }

        void OnDestroy()
        {
            if (_state != null) _state.Changed -= OnChanged;
        }

        void OnChanged(PauseReason previous, PauseReason next) => Show(next != PauseReason.None);

        void Show(bool visible)
        {
            if (visible)
            {
                float yaw = _camera.eulerAngles.y;
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                transform.SetPositionAndRotation(_camera.position + rotation * Vector3.forward * _distance, rotation);
            }

            _label.gameObject.SetActive(visible);
        }
    }
}
