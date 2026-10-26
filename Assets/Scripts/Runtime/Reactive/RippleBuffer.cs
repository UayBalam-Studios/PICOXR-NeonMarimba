using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Ground ripples (GM-16): a ring of 8. Each strike pushes its bar's position projected to y = 0, its note color
    /// and its velocity as strength (scaled for loop notes); the oldest ripple is overwritten. The arrays match the
    /// _NM_Ripples (xyz origin, w start time) and _NM_RippleColors (rgb, a strength) globals; _NM_RippleNotes (MIDI note,
    /// the fundamental's band, strength, 1 for a loop note) lets the world's struck things bounce and pulses run on the
    /// same timeline (GM-18).
    /// </summary>
    public sealed class RippleBuffer
    {
        public const int Capacity = 8;

        // Far enough in the past that an empty slot never shows.
        const float EmptyStartTime = -10000f;

        readonly float _loopScale;
        readonly Vector4[] _origins = new Vector4[Capacity];
        readonly Vector4[] _colors = new Vector4[Capacity];
        readonly Vector4[] _notes = new Vector4[Capacity];
        int _next;

        public RippleBuffer(float loopReactiveScale)
        {
            _loopScale = loopReactiveScale;
            Clear();
        }

        public Vector4[] Origins => _origins;
        public Vector4[] Colors => _colors;
        public Vector4[] Notes => _notes;

        /// <param name="color">Linear note color.</param>
        /// <param name="midi">The struck note; −1 when unknown.</param>
        /// <param name="band">The band its fundamental falls in (ChannelState.FundamentalBand); −1 when unknown.</param>
        public void Push(Vector3 worldPos, Color color, float strength, float time, bool fromLoop, int midi = -1, int band = -1)
        {
            float scaled = fromLoop ? strength * _loopScale : strength;
            _origins[_next] = new Vector4(worldPos.x, 0f, worldPos.z, time);
            _colors[_next] = new Vector4(color.r, color.g, color.b, scaled);
            _notes[_next] = new Vector4(midi, band, scaled, fromLoop ? 1f : 0f);
            _next = (_next + 1) % Capacity;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
            {
                _origins[i] = new Vector4(0f, 0f, 0f, EmptyStartTime);
                _colors[i] = Vector4.zero;
                _notes[i] = new Vector4(-1f, -1f, 0f, 0f);
            }

            _next = 0;
        }
    }
}
