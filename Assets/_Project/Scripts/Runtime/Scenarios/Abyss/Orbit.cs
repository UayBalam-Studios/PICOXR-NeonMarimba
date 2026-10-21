using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Abyss
{
    /// <summary>
    /// Circles the origin at a constant angular speed, facing along its path (the Abyss whale, GM-21). Uses reactive
    /// time, so it holds still on pause.
    /// </summary>
    public sealed class Orbit : MonoBehaviour
    {
        [SerializeField] float _radius = 70f;
        [SerializeField] float _height = 18f;
        [SerializeField] float _degreesPerSecond = 1.2f;
        [SerializeField] float _startDegrees;

        ReactiveGlobals _globals;

        public void Configure(float radius, float height, float degreesPerSecond, float startDegrees)
        {
            _radius = radius;
            _height = height;
            _degreesPerSecond = degreesPerSecond;
            _startDegrees = startDegrees;
        }

        /// <summary>The orbit angle in degrees (clockwise from +Z seen from above) after <paramref name="time"/> seconds.</summary>
        public static float AngleAt(float startDegrees, float degreesPerSecond, float time) => startDegrees + degreesPerSecond * time;

        public static Vector3 PositionAt(float radius, float height, float angleDegrees) =>
            Quaternion.Euler(0f, angleDegrees, 0f) * Vector3.forward * radius + Vector3.up * height;

        void Start()
        {
            GameServices.Registry.TryGet(out _globals);
            Apply(0f);
        }

        void Update()
        {
            if (_globals != null) Apply(_globals.ReactiveTime);
        }

        void Apply(float time)
        {
            float angle = AngleAt(_startDegrees, _degreesPerSecond, time);
            transform.localPosition = PositionAt(_radius, _height, angle);

            // Clockwise travel: the tangent points 90° further around.
            transform.localRotation = Quaternion.Euler(0f, angle + 90f * Mathf.Sign(_degreesPerSecond), 0f);
        }
    }
}
