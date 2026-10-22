using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Abyss
{
    /// <summary>
    /// JellyRise (GM-21), plain C#: each time the lane's energy crosses the threshold upward the target height offset
    /// rises by a step (capped); the jelly approaches it at the rise speed, then the target sinks back at the sink
    /// speed.
    /// </summary>
    public sealed class JellyRiseState
    {
        readonly float _threshold;
        readonly float _step;
        readonly float _cap;
        readonly float _riseSpeed;
        readonly float _sinkSpeed;
        bool _above;

        public JellyRiseState(float threshold, float step, float cap, float riseSpeed, float sinkSpeed)
        {
            _threshold = threshold;
            _step = step;
            _cap = cap;
            _riseSpeed = riseSpeed;
            _sinkSpeed = sinkSpeed;
        }

        public float Offset { get; private set; }
        public float Target { get; private set; }

        public float Update(float energy, float dt)
        {
            bool above = energy >= _threshold;
            if (above && !_above) Target = Mathf.Min(Target + _step, _cap);
            _above = above;

            if (Offset < Target)
            {
                Offset = Mathf.Min(Target, Offset + _riseSpeed * dt);
            }
            else
            {
                Target = Mathf.Max(0f, Target - _sinkSpeed * dt);
                Offset = Target;
            }

            return Offset;
        }
    }

    /// <summary>
    /// A jellyfish that rises with its lane (GM-21) and bobs gently. Reads the visible lane energy through the
    /// registry; freezes with reactive time on pause.
    /// </summary>
    public sealed class JellyRise : MonoBehaviour
    {
        [SerializeField] int _lane;
        [Range(0f, 1f)] [SerializeField] float _bobPhase;

        JellyRiseState _state;
        ReactiveGlobals _globals;
        Vector3 _basePosition;
        float _lastTime;

        public void Configure(int lane, float bobPhase)
        {
            _lane = lane;
            _bobPhase = bobPhase;
        }

        void Awake()
        {
            _basePosition = transform.localPosition;
            _state = new JellyRiseState(AbyssLayout.JellyRiseThreshold, AbyssLayout.JellyRiseStep, AbyssLayout.JellyRiseCap,
                AbyssLayout.JellyRiseSpeed, AbyssLayout.JellySinkSpeed);
        }

        void Start() => GameServices.Registry.TryGet(out _globals);

        void Update()
        {
            if (_globals == null) return;

            float time = _globals.ReactiveTime;
            float dt = time - _lastTime;
            _lastTime = time;
            if (dt <= 0f) return;

            float offset = _state.Update(_globals.State.Visible[_lane], dt);
            float bob = AbyssLayout.JellyBobAmplitude * Mathf.Sin(2f * Mathf.PI * (AbyssLayout.JellyBobHz * time + _bobPhase));
            transform.localPosition = _basePosition + Vector3.up * (offset + bob);
        }
    }
}
