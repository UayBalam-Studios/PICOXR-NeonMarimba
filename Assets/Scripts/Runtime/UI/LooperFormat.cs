using System;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Looper;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The looper console's texts (UI-08), plain C#: the status chip's strings, built once per language (UI-18), and the
    /// time readout "m:ss / m:ss" written into a caller-owned char buffer (TMP_Text.SetCharArray), so the console
    /// allocates nothing per frame.
    /// </summary>
    public sealed class LooperFormat
    {
        /// <summary>"m:ss / m:ss".</summary>
        public const int TimeLength = 11;

        [Localized] public const string Ready = "Ready";
        [Localized] public const string Armed = "Armed · play a note";
        [Localized] public const string Recording = "Recording";
        [Localized] public const string Stopped = "Stopped";
        [Localized] public const string SnapOn = "Loops snap to whole bars";
        [Localized] public const string SnapOff = "Free timing";
        [Localized] const string OverdubFormat = "Overdub · layer {0}";
        [Localized] const string PlayingFormat = "Playing · {0} of {1}";

        readonly int _maxLayers;
        readonly string[] _overdub;
        readonly string[] _playing;
        string _ready = Ready, _armed = Armed, _recording = Recording, _stopped = Stopped;

        /// <param name="localization">The UI language; null: English.</param>
        public LooperFormat(int maxLayers, LocalizationService localization = null)
        {
            _maxLayers = Mathf.Max(1, maxLayers);
            _overdub = new string[_maxLayers + 1];
            _playing = new string[_maxLayers + 1];
            Localize(localization);
        }

        /// <summary>The snap line under the metronome, metronome on.</summary>
        public string SnapOnText { get; private set; } = SnapOn;

        /// <summary>The snap line under the metronome, metronome off.</summary>
        public string SnapOffText { get; private set; } = SnapOff;

        /// <summary>Builds every string in <paramref name="localization"/>'s language (once per language change).</summary>
        public void Localize(LocalizationService localization)
        {
            _ready = localization.T(Ready);
            _armed = localization.T(Armed);
            _recording = localization.T(Recording);
            _stopped = localization.T(Stopped);
            SnapOnText = localization.T(SnapOn);
            SnapOffText = localization.T(SnapOff);
            string overdub = localization.T(OverdubFormat);
            string playing = localization.T(PlayingFormat);
            for (int i = 0; i <= _maxLayers; i++)
            {
                _overdub[i] = string.Format(overdub, i);
                _playing[i] = string.Format(playing, i, _maxLayers);
            }
        }

        /// <summary>The status chip's text for <paramref name="state"/> with <paramref name="layers"/> layers (the one recording included).</summary>
        public string Status(LoopState state, int layers)
        {
            int i = Mathf.Clamp(layers, 0, _playing.Length - 1);
            switch (state)
            {
                case LoopState.Armed:
                    return _armed;
                case LoopState.Recording:
                    return _recording;
                case LoopState.Overdubbing:
                    return _overdub[i];
                case LoopState.Playing:
                    return _playing[i];
                case LoopState.Stopped:
                    return _stopped;
                default:
                    return _ready;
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
