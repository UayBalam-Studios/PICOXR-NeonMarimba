using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The menu hint (UI-16, mockup "Menu hint"): a small "Menu · Pause" tag floating MenuHintAbove over the left controller,
    /// where the Menu button is, turned to the player. It shows in Play, unpaused, with the left controller tracked, until
    /// the player has opened the pause menu with the Menu button MenuHintOpens times (ProgressService.MenuOpens) — and
    /// always while the tour asks for the menu (<see cref="Emphasis"/>), breathing. Ray-transparent (no raycaster).
    /// </summary>
    public sealed class MenuHintView : MonoBehaviour
    {
        [SerializeField] UIConfig _config;
        [SerializeField] Canvas _canvas;
        [SerializeField] CanvasGroup _group;
        [Tooltip("The left controller's mallet rig (the Menu button's hand).")]
        [SerializeField] MalletRig _left;

        Transform _camera;
        GameFlow _flow;
        SessionState _session;
        ProgressService _progress;
        bool _visible;
        float _clock;

        /// <summary>The tour's Menu step: the tag shows whatever the count, and breathes.</summary>
        public bool Emphasis { get; set; }

        public bool IsVisible => _visible;

        void Awake()
        {
            _canvas.enabled = false;
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _camera = origin.Camera.transform;
            GameServices.Registry.TryGet(out _flow);
            GameServices.Registry.TryGet(out _session);
            GameServices.Registry.TryGet(out _progress);
        }

        /// <summary>Whether the tag shows (UI-16), plain logic.</summary>
        public static bool ShouldShow(bool play, bool paused, bool tracked, int menuOpens, int opensToLearn, bool emphasis) =>
            play && !paused && tracked && (emphasis || menuOpens < opensToLearn);

        void LateUpdate()
        {
            bool play = _flow == null || _flow.State == FlowState.Play;
            bool paused = _session != null && _session.IsPaused;
            int opens = _progress != null ? _progress.MenuOpens : 0;
            bool show = _camera != null && _left != null &&
                        ShouldShow(play, paused, _left.IsTracked, opens, _config.MenuHintOpens, Emphasis);
            if (show != _visible)
            {
                _visible = show;
                _canvas.enabled = show;
            }

            if (!show) return;

            _clock += Time.unscaledDeltaTime;
            Vector3 position = _left.transform.position + Vector3.up * _config.MenuHintAbove;
            Vector3 away = position - _camera.position;
            Quaternion rotation = away.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(away.normalized, Vector3.up) : transform.rotation;
            transform.SetPositionAndRotation(position, rotation); // the canvas faces −z
            _group.alpha = Emphasis ? 0.65f + 0.35f * Mathf.Cos(2f * Mathf.PI * _config.MenuHintPulseHz * _clock) : 1f;
        }
    }
}
