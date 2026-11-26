using System;
using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Head-locked black fade quad 0.3 m ahead of the Main Camera (XR-06, GM-25). Uses ScreenFade.mat (URP Unlit,
    /// transparent) until NM_Fade exists.
    /// </summary>
    public sealed class ScreenFade : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Renderer _quad;

        Material _material;
        float _alpha;
        float _from;
        float _to;
        float _duration;
        float _elapsed = -1f;
        Action _onComplete;

        public float Alpha => _alpha;
        public bool IsFading => _elapsed >= 0f;

        void Awake()
        {
            _material = _quad.material; // per-instance copy, created once
            SetAlpha(0f);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<ScreenFade>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out ScreenFade current) && current == this)
            {
                GameServices.Registry.Unregister<ScreenFade>();
            }
        }

        /// <summary>Fades to <paramref name="alpha"/> (0 clear, 1 black) over <paramref name="seconds"/>.</summary>
        public void FadeTo(float alpha, float seconds, Action onComplete = null)
        {
            _from = _alpha;
            _to = Mathf.Clamp01(alpha);
            _duration = Mathf.Max(0f, seconds);
            _elapsed = 0f;
            _onComplete = onComplete;
            if (_duration <= 0f) Finish();
        }

        void Update()
        {
            if (_elapsed < 0f) return;

            _elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(_from, _to, Mathf.Clamp01(_elapsed / _duration)));
            if (_elapsed >= _duration) Finish();
        }

        void Finish()
        {
            SetAlpha(_to);
            _elapsed = -1f;
            Action callback = _onComplete;
            _onComplete = null;
            callback?.Invoke();
        }

        void SetAlpha(float alpha)
        {
            _alpha = alpha;
            _material.SetColor(BaseColorId, new Color(0f, 0f, 0f, alpha));
            _quad.enabled = alpha > 0.001f;
        }
    }
}
