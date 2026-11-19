using System;
using ByteDance.PICO.XR;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// What <see cref="PicoEventGuard"/> does with each PICO SDK event, plain C# and safe on any thread (TECH-14): a log-level
    /// change is applied here, without the SDK's own log line, and every other event goes to the SDK's handler; an exception
    /// from it is reported and never reaches the native caller. Allocation-free.
    /// </summary>
    public sealed class PicoEventRouter
    {
        /// <summary>The level sits after the event's first four bytes, where the SDK's handler reads it.</summary>
        public const int LogLevelOffset = 4;

        readonly XrEventDataBufferCallBack _forward;
        readonly Action<XrStructureType, Exception> _onException;

        public PicoEventRouter(XrEventDataBufferCallBack forward, Action<XrStructureType, Exception> onException)
        {
            _forward = forward;
            _onException = onException;
        }

        public void Handle(ref XrEventDataBuffer eventData)
        {
            if (TryApplyLogLevel(ref eventData)) return;

            try
            {
                _forward?.Invoke(ref eventData);
            }
            catch (Exception e)
            {
                _onException?.Invoke(eventData.type, e);
            }
        }

        /// <summary>
        /// For XR_TYPE_EVENT_LOG_LEVEL_CHANGE, sets <see cref="PLog.logLevel"/> as the SDK's handler does and returns true. The
        /// SDK then logs through <see cref="PLog.d"/>, which reads Time.frameCount: off Unity's main thread that throws.
        /// </summary>
        public static bool TryApplyLogLevel(ref XrEventDataBuffer eventData)
        {
            if (eventData.type != XrStructureType.XR_TYPE_EVENT_LOG_LEVEL_CHANGE) return false;

            byte[] data = eventData.data;
            if (data != null && data.Length >= LogLevelOffset + sizeof(int))
            {
                PLog.logLevel = (PLog.LogLevel)BitConverter.ToInt32(data, LogLevelOffset);
            }

            return true;
        }
    }
}
