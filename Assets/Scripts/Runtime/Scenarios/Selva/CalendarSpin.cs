using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Turns the calendar wheel's number and day rings about their facing axis (<see cref="CalendarSpinState"/>), on
    /// reactive time so it holds still while paused. Speeds come from SelvaConfig.
    /// </summary>
    public sealed class CalendarSpin : MonoBehaviour
    {
        [SerializeField] SelvaConfig _config;
        [SerializeField] Transform _numbers;
        [SerializeField] Transform _days;

        readonly CalendarSpinState _state = new CalendarSpinState();
        ReactiveGlobals _globals;
        Quaternion _numbersBase, _daysBase;
        float _lastTime;

        void Awake()
        {
            _numbersBase = _numbers.localRotation;
            _daysBase = _days.localRotation;
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _globals);
            _lastTime = _globals != null ? _globals.ReactiveTime : Time.time;
        }

        void Update()
        {
            float time = _globals != null ? _globals.ReactiveTime : Time.time;
            float envelope = _globals != null ? _globals.Surge.Envelope : 0f;
            float speed = CalendarSpinState.Speed(_config.CalendarIdleSpeed, _config.CalendarSurgeSpeed, _config.MaxSpinSpeed, envelope);
            _state.Step(Mathf.Max(0f, time - _lastTime), speed);
            _lastTime = time;
            _numbers.localRotation = _numbersBase * Quaternion.AngleAxis(_state.NumbersAngle, Vector3.forward);
            _days.localRotation = _daysBase * Quaternion.AngleAxis(_state.DaysAngle, Vector3.forward);
        }
    }
}
