using System;
using UayBalam.NeonMarimba.Looper;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The looper console's texts (UI-08), plain C#: the status chip's strings, built once, and the time readout
    /// "m:ss / m:ss" written into a caller-owned char buffer (TMP_Text.SetCharArray), so the console allocates nothing
    /// per frame.
    /// </summary>
    public sealed class LooperFormat
    {
        /// <summary>"m:ss / m:ss".</summary>
        public const int TimeLength = 11;

        public const string Ready = "Ready";
        public const string Armed = "Armed · play a note";
        public const string Recording = "Recording";
        public const string Stopped = "Stopped";
        public const string SnapOn = "Loops snap to whole bars";
        public const string SnapOff = "Free timing";

        readonly string[] _overdub;
        readonly string[] _playing;

        public LooperFormat(int maxLayers)
        {
            maxLayers = Mathf.Max(1, maxLayers);
            _overdub = new string[maxLayers + 1];
            _playing = new string[maxLayers + 1];
            for (int i = 0; i <= maxLayers; i++)
            {
                _overdub[i] = "Overdub · layer " + i;
                _playing[i] = "Playing · " + i + " of " + maxLayers;
            }
        }

        /// <summary>The status chip's text for <paramref name="state"/> with <paramref name="layers"/> layers (the one recording included).</summary>
        public string Status(LoopState state, int layers)
        {
            int i = Mathf.Clamp(layers, 0, _playing.Length - 1);
            switch (state)
            {
                case LoopState.Armed:
                    return Armed;
                case LoopState.Recording:
                    return Recording;
                case LoopState.Overdubbing:
                    return _overdub[i];
                case LoopState.Playing:
                    return _playing[i];
                case LoopState.Stopped:
                    return Stopped;
                default:
                    return Ready;
            }
        }

        /// <summary>Whole seconds shown for a time: the elapsed part floors, so 0:00 lasts a full second.</summary>
        public static int Seconds(double time) => time > 0.0 ? (int)Math.Floor(time + 1e-6) : 0;

        /// <summary>A loop's length in whole seconds, rounded (a 9.6 s loop reads 0:10).</summary>
        public static int LengthSeconds(double length) => length > 0.0 ? (int)Math.Round(length, MidpointRounding.AwayFromZero) : 0;

        /// <summary>Writes "m:ss / m:ss" into <paramref name="buffer"/> (at least <see cref="TimeLength"/> chars); returns the length.</summary>
        public static int WriteTime(int seconds, int totalSeconds, char[] buffer)
        {
            int at = WriteClock(seconds, buffer, 0);
            buffer[at++] = ' ';
            buffer[at++] = '/';
            buffer[at++] = ' ';
            return WriteClock(totalSeconds, buffer, at);
        }

        /// <summary>"m:ss" from <paramref name="at"/>, minutes 0–9; returns the index after it.</summary>
        static int WriteClock(int seconds, char[] buffer, int at)
        {
            seconds = Mathf.Clamp(seconds, 0, 9 * 60 + 59);
            buffer[at++] = (char)('0' + seconds / 60);
            buffer[at++] = ':';
            buffer[at++] = (char)('0' + seconds % 60 / 10);
            buffer[at++] = (char)('0' + seconds % 10);
            return at;
        }
    }
}
