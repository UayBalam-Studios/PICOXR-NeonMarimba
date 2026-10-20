using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Idle behavior (GM-17): in Idle the transform's scale breathes between 1 and MaxScale over Period seconds,
    /// weighted by the Idle level; while playing it stays at its base scale.
    /// </summary>
    public sealed class IdleScaleBreath : MonoBehaviour
    {
        [SerializeField] float _maxScale = 1.03f;
        [SerializeField] float _period = 6f;

        ReactiveGlobals _globals;
        Vector3 _baseScale;

        public void Configure(float maxScale, float period)
        {
            _maxScale = maxScale;
            _period = period;
        }

        void Awake() => _baseScale = transform.localScale;

        void Start() => GameServices.Registry.TryGet(out _globals);

        void Update()
        {
            if (_globals == null) return;

            float wave = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * _globals.ReactiveTime / Mathf.Max(0.01f, _period));
            float scale = 1f + (_maxScale - 1f) * wave * _globals.Idle.Idle;
            transform.localScale = _baseScale * scale;
        }
    }
}
