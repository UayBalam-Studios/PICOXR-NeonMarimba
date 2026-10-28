using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// A slow slide (GM-30: the mask's float, the bust's scan ring, the cinnabar's scan sheet): the local position moves
    /// Amplitude metres along Axis (in the parent's space) from its base, as a sine swing or a rise and fall
    /// (<see cref="MotionCurves"/>), at FrequencyHz. Uses reactive time, so it freezes on pause.
    /// </summary>
    public sealed class SinusoidSlide : MonoBehaviour
    {
        [SerializeField] Vector3 _axis = Vector3.up;
        [SerializeField] float _amplitude = 0.05f;
        [SerializeField] float _frequencyHz = 0.1f;
        [Range(0f, 1f)] [SerializeField] float _phase;
        [SerializeField] MotionCurves.Wave _wave;

        ReactiveGlobals _globals;
        Vector3 _basePosition;

        public void Configure(Vector3 axis, float amplitude, float frequencyHz, float phase, MotionCurves.Wave wave)
        {
            _axis = axis;
            _amplitude = amplitude;
            _frequencyHz = frequencyHz;
            _phase = phase;
            _wave = wave;
        }

        void Awake() => _basePosition = transform.localPosition;

        void Start() => GameServices.Registry.TryGet(out _globals);

        void Update()
        {
            float time = _globals != null ? _globals.ReactiveTime : Time.time;
            transform.localPosition = _basePosition + _axis * (_amplitude * MotionCurves.Value(_wave, time, _frequencyHz, _phase));
        }
    }
}
