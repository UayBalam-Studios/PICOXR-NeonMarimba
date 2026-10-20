using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.CrystalCavern
{
    /// <summary>Generic Surge reactor: scales its target by lerp(1, Scale, eased Surge envelope).</summary>
    public sealed class SurgeScale : MonoBehaviour
    {
        [SerializeField] Transform _target;
        [SerializeField] float _scale = 1.15f;

        ReactiveGlobals _globals;
        Vector3 _baseScale;

        public void Configure(Transform target, float scale)
        {
            _target = target;
            _scale = scale;
        }

        void Awake() => _baseScale = _target.localScale;

        void Start() => GameServices.Registry.TryGet(out _globals);

        void Update()
        {
            if (_globals == null) return;

            float envelope = _globals.Surge.Envelope;
            float eased = envelope * envelope * (3f - 2f * envelope);
            _target.localScale = _baseScale * Mathf.Lerp(1f, _scale, eased);
        }
    }
}
