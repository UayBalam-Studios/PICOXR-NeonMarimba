using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Playing density (GM-17): the last 64 strike times; Rate = notes per second over DensityWindow; Intensity =
    /// clamp01(Rate / FullIntensityRate), smoothed with IntensityTau.
    /// </summary>
    public sealed class DensityMeter
    {
        const int Capacity = 64;

        readonly ReactiveConfig _config;
        readonly float[] _times = new float[Capacity];
        int _next;

        public DensityMeter(ReactiveConfig config)
        {
            _config = config;
            Clear();
        }

        public float Rate { get; private set; }
        public float Intensity { get; private set; }

        public void AddStrike(float time)
        {
            _times[_next] = time;
            _next = (_next + 1) % Capacity;
        }

        public void Tick(float time, float dt)
        {
            float from = time - _config.DensityWindow;
            int count = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (_times[i] > from && _times[i] <= time) count++;
            }

            Rate = count / _config.DensityWindow;
            float target = Mathf.Clamp01(Rate / _config.FullIntensityRate);
            Intensity = Mathf.Lerp(Intensity, target, 1f - Mathf.Exp(-dt / _config.IntensityTau));
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++) _times[i] = float.NegativeInfinity;
            _next = 0;
            Rate = 0f;
            Intensity = 0f;
        }
    }
}
