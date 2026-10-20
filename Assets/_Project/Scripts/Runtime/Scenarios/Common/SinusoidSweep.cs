using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// A slow rotation sweep (GM-20 lasers): the local rotation swings ±AmplitudeDegrees about Axis at FrequencyHz,
    /// from its base rotation. Uses reactive time, so it freezes on pause.
    /// </summary>
    public sealed class SinusoidSweep : MonoBehaviour
    {
        [SerializeField] Vector3 _axis = Vector3.forward;
        [SerializeField] float _amplitudeDegrees = 10f;
        [SerializeField] float _frequencyHz = 0.05f;
        [Range(0f, 1f)] [SerializeField] float _phase;

        ReactiveGlobals _globals;
        Quaternion _baseRotation;

        public void Configure(Vector3 axis, float amplitudeDegrees, float frequencyHz, float phase)
        {
            _axis = axis;
            _amplitudeDegrees = amplitudeDegrees;
            _frequencyHz = frequencyHz;
            _phase = phase;
        }

        void Awake() => _baseRotation = transform.localRotation;

        void Start() => GameServices.Registry.TryGet(out _globals);

        void Update()
        {
            float time = _globals != null ? _globals.ReactiveTime : Time.time;
            float angle = _amplitudeDegrees * Mathf.Sin(2f * Mathf.PI * (_frequencyHz * time + _phase));
            transform.localRotation = _baseRotation * Quaternion.AngleAxis(angle, _axis);
        }
    }
}
