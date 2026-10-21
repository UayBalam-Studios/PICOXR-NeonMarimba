using TMPro;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The scenario title card (UI-09), placeholder TMP until Phase 6 restyles it: the scenario name centered
    /// TitleCardDistance ahead at eye height + TitleCardAboveEye, yaw-only, shown TitleCardHoldSeconds with
    /// TitleCardFadeSeconds fades.
    /// </summary>
    public sealed class TitleCardPlaceholderView : MonoBehaviour
    {
        [SerializeField] UIConfig _config;
        [SerializeField] Transform _camera;
        [SerializeField] TextMeshPro _text;

        float _elapsed = -1f;

        void Awake()
        {
            _text.alpha = 0f;
            _text.enabled = false;
        }

        public void Show(string title)
        {
            float yaw = _camera.eulerAngles.y;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 position = _camera.position + rotation * Vector3.forward * _config.TitleCardDistance;
            position.y = _camera.position.y + _config.TitleCardAboveEye;
            transform.SetPositionAndRotation(position, rotation);

            _text.SetText(title);
            _text.alpha = 0f;
            _text.enabled = true;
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
                _text.enabled = false;
                _elapsed = -1f;
                return;
            }

            _text.alpha = Mathf.Clamp01(alpha);
        }
    }
}
