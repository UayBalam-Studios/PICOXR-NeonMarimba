using System;
using System.Threading;
using ByteDance.PICO.XR;
using NUnit.Framework;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>TECH-14: the PICO SDK's log-level event, off Unity's main thread as the SDK's Java receiver sends it.</summary>
    public class PicoEventGuardTests
    {
        const XrStructureType LogLevelChange = XrStructureType.XR_TYPE_EVENT_LOG_LEVEL_CHANGE;
        const XrStructureType SessionState = XrStructureType.XR_TYPE_EVENT_DATA_SESSION_STATE_CHANGED;

        PLog.LogLevel _savedLevel;

        [SetUp]
        public void SaveLevel() => _savedLevel = PLog.logLevel;

        [TearDown]
        public void RestoreLevel() => PLog.logLevel = _savedLevel;

        static XrEventDataBuffer Event(XrStructureType type, PLog.LogLevel level = PLog.LogLevel.Unknow)
        {
            var e = new XrEventDataBuffer { type = type, data = new byte[4000] };
            BitConverter.GetBytes((int)level).CopyTo(e.data, PicoEventRouter.LogLevelOffset);
            return e;
        }

        /// <summary>Runs <paramref name="action"/> on a worker thread and returns what it threw.</summary>
        static Exception OffMainThread(Action action)
        {
            Exception thrown = null;
            var thread = new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    thrown = e;
                }
            });
            thread.Start();
            Assert.IsTrue(thread.Join(5000), "The worker thread didn't finish.");
            return thrown;
        }

        [Test]
        public void SdkHandler_IsFound()
        {
            Assert.IsNotNull(PicoEventGuard.FindSdkHandler(),
                $"PXR_Loader.{PicoEventGuard.SdkHandlerName}(ref XrEventDataBuffer) is gone from this PICO SDK: re-check TECH-14's guard.");
        }

        [Test]
        public void SdkHandler_OffTheMainThread_ThrowsOnALogLevelEvent()
        {
            // The launch crash: the SDK's handler logs the new level through PLog.d, which reads Time.frameCount.
            XrEventDataBufferCallBack sdk = PicoEventGuard.FindSdkHandler();
            Exception thrown = OffMainThread(() =>
            {
                XrEventDataBuffer e = Event(LogLevelChange, PLog.LogLevel.LogDebug);
                sdk(ref e);
            });

            if (thrown == null) Assert.Ignore("This PICO SDK no longer throws here; TECH-14's guard is now only a safety net.");
            StringAssert.Contains("main thread", thrown.Message);
        }

        [Test]
        public void Router_WithTheSdkHandler_AppliesALogLevelEventOffTheMainThread()
        {
            Exception reported = null;
            var router = new PicoEventRouter(PicoEventGuard.FindSdkHandler(), (type, e) => reported = e);
            PLog.logLevel = PLog.LogLevel.LogWarn;

            Exception thrown = OffMainThread(() =>
            {
                XrEventDataBuffer e = Event(LogLevelChange, PLog.LogLevel.LogDebug);
                router.Handle(ref e);
            });

            Assert.IsNull(thrown);
            Assert.IsNull(reported);
            Assert.AreEqual(PLog.LogLevel.LogDebug, PLog.logLevel);
        }

        [Test]
        public void Router_ForwardsEveryOtherEvent()
        {
            int forwarded = 0;
            XrStructureType seen = default;
            var router = new PicoEventRouter((ref XrEventDataBuffer e) =>
            {
                forwarded++;
                seen = e.type;
            }, null);

            XrEventDataBuffer session = Event(SessionState);
            router.Handle(ref session);
            XrEventDataBuffer level = Event(LogLevelChange, PLog.LogLevel.LogInfo);
            router.Handle(ref level);

            Assert.AreEqual(1, forwarded);
            Assert.AreEqual(SessionState, seen);
            Assert.AreEqual(PLog.LogLevel.LogInfo, PLog.logLevel);
        }

        [Test]
        public void Router_ReportsAnExceptionFromTheSdk_InsteadOfThrowing()
        {
            XrStructureType reportedType = default;
            Exception reported = null;
            var router = new PicoEventRouter((ref XrEventDataBuffer e) => throw new InvalidOperationException("boom"),
                (type, e) =>
                {
                    reportedType = type;
                    reported = e;
                });

            Exception thrown = OffMainThread(() =>
            {
                XrEventDataBuffer e = Event(SessionState);
                router.Handle(ref e);
            });

            Assert.IsNull(thrown);
            Assert.IsInstanceOf<InvalidOperationException>(reported);
            Assert.AreEqual(SessionState, reportedType);
        }

        [Test]
        public void Router_TakesAShortLogLevelEvent_WithoutChangingTheLevel()
        {
            bool forwarded = false;
            var router = new PicoEventRouter((ref XrEventDataBuffer e) => forwarded = true, null);
            PLog.logLevel = PLog.LogLevel.LogWarn;

            var shortEvent = new XrEventDataBuffer { type = LogLevelChange, data = new byte[2] };
            router.Handle(ref shortEvent);

            Assert.IsFalse(forwarded);
            Assert.AreEqual(PLog.LogLevel.LogWarn, PLog.logLevel);
        }
    }
}
