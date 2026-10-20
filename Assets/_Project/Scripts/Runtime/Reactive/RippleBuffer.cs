using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Ground ripples (GM-16): a ring of 8. Each strike pushes its bar's position projected to y = 0, its note color
    /// and its velocity as strength (scaled for loop notes); the oldest ripple is overwritten. The arrays match the
    /// _NM_Ripples (xyz origin, w start time) and _NM_RippleColors (rgb, a strength) globals.
    /// </summary>
    public sealed class RippleBuffer
    {
        public const int Capacity = 8;

        // Far enough in the past that an empty slot never shows.
        const float EmptyStartTime = -10000f;

        readonly float _loopScale;
        readonly Vector4[] _origins = new Vector4[Capacity];
        readonly Vector4[] _colors = new Vector4[Capacity];
        int _next;

        public RippleBuffer(float loopReactiveScale)
        {
            _loopScale = loopReactiveScale;
            Clear();
        }

        public Vector4[] Origins => _origins;
        public Vector4[] Colors => _colors;

        /// <param name="color">Linear note color.</param>
        public void Push(Vector3 worldPos, Color color, float strength, float time, bool fromLoop)
        {
            _origins[_next] = new Vector4(worldPos.x, 0f, worldPos.z, time);
            _colors[_next] = new Vector4(color.r, color.g, color.b, fromLoop ? strength * _loopScale : strength);
            _next = (_next + 1) % Capacity;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
            {
                _origins[i] = new Vector4(0f, 0f, 0f, EmptyStartTime);
                _colors[i] = Vector4.zero;
            }

            _next = 0;
        }
    }
}
