using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Localization;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The world's title card (UI-09): its name in TitleCardFontSize, centered TitleCardDistance ahead at eye height +
    /// TitleCardAboveEye, yaw-only, shown TitleCardHoldSeconds with TitleCardFadeSeconds fades. Shown only in Play (not
    /// over the safety or calibration panels).
    /// </summary>
    public sealed class TitleCardView : MonoBehaviour
    {
        [SerializeField] UIConfig _config;
        [SerializeField] Canvas _canvas;
        [SerializeField] CanvasGroup _group;
        [SerializeField, RuntimeText(KeepFont = true)] TMP_Text _text;

        Transform _camera;
        GameFlow _flow;
        float _elapsed = -1f;

        void Awake()
        {
            _canvas.enabled = false;
            _group.alpha = 0f;
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _camera = origin.Camera.transform;
            GameServices.Registry.TryGet(out _flow);
        }

        public void Show(string title)
        {
            if (_camera == null || (_flow != null && _flow.State != FlowState.Play)) return;

            float yaw = _camera.eulerAngles.y;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 position = _camera.position + rotation * Vector3.forward * _config.TitleCardDistance;
            position.y = _camera.position.y + _config.TitleCardAboveEye;
            transform.SetPositionAndRotation(position, rotation);

            _text.SetText(title);
            _group.alpha = 0f;
            _canvas.enabled = true;
            _elapsed = 0f;
        }

        void Update()
        {
            if (_elapsed < 0f) return;

            _elapsed += Time.unscaledDeltaTime;
            float fade = Mathf.Max(0.0001f, _config.TitleCardFadeSeconds);
            float hold = _config.TitleCardHoldSeconds;
            float alpha = _elapsed < fade ? _elapsed / fade
                : _elapsed < fade + hold ? 1f
                : 1f - (_elapsed - fade - hold) / fade;

            if (alpha <= 0f && _elapsed > fade)
            {
                _canvas.enabled = false;
                _elapsed = -1f;
                return;
            }

            _group.alpha = Mathf.Clamp01(alpha);
        }
    }
}
