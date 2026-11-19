using System;
using System.Reflection;
using AOT;
using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// TECH-14: works around a launch crash in the PICO Unity SDK (6.1.1 as installed, still in 6.2.0). When PICO OS changes the
    /// SDK's log level (the <c>android.intent.action.loglevel_refresh</c> broadcast; the OS sends it, for one, when an app shows
    /// no frame for 7.5 s), the SDK's Java receiver calls its event callback, <c>PXR_Loader.XrEventDataBufferFunction</c>, on
    /// Android's UI thread. For XR_TYPE_EVENT_LOG_LEVEL_CHANGE that handler logs through <see cref="PLog.d"/>, which reads
    /// Time.frameCount; off Unity's main thread that throws, the exception reaches native code, and the app aborts (SIGABRT,
    /// "uncaught exception of type Il2CppExceptionWrapper"; on the emulator a SIGSEGV loop).
    /// <para>
    /// The guard registers its own callback in the SDK's place, right after XR Management initializes the PICO loader
    /// (AfterAssembliesLoaded), and again from GameBootstrap. <see cref="PicoEventRouter"/> applies log-level changes itself and
    /// forwards every other event to the SDK's handler, found by reflection. If this SDK has no such handler the guard stays off
    /// and says so (an EditMode test fails first). Static because IL2CPP's reverse P/Invoke callbacks must be static.
    /// </para>
    /// </summary>
    public static class PicoEventGuard
    {
        public const string SdkHandlerName = "XrEventDataBufferFunction";

        // The delegate handed to native code; a static field, so it's never collected.
        static readonly XrEventDataBufferCallBack Callback = OnEvent;

        static PicoEventRouter _router;
        static bool _missingReported;

        public static bool IsInstalled => _router != null;

        /// <summary>Registers the guard's callback (again, if it already is). Main thread only.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        public static void Install()
        {
            if (_router == null)
            {
                XrEventDataBufferCallBack sdk = FindSdkHandler();
                if (sdk == null)
                {
                    if (!_missingReported) Log.Warning($"PicoEventGuard: PXR_Loader.{SdkHandlerName} not found; the SDK's log-level crash isn't guarded.");
                    _missingReported = true;
                    return;
                }

                _router = new PicoEventRouter(sdk, ReportException);
            }

            PXR_Plugin.System.UPxr_SetXrEventDataBufferCallBack(Callback);
        }

        /// <summary>The SDK's own event handler, or null when this SDK has none with the expected signature.</summary>
        public static XrEventDataBufferCallBack FindSdkHandler()
        {
            MethodInfo method = typeof(PXR_Loader).GetMethod(SdkHandlerName, BindingFlags.NonPublic | BindingFlags.Static, null,
                new[] { typeof(XrEventDataBuffer).MakeByRefType() }, null);
            if (method == null || method.ReturnType != typeof(void)) return null;

            return Delegate.CreateDelegate(typeof(XrEventDataBufferCallBack), method, false) as XrEventDataBufferCallBack;
        }

        [MonoPInvokeCallback(typeof(XrEventDataBufferCallBack))]
        static void OnEvent(ref XrEventDataBuffer eventData)
        {
            PicoEventRouter router = _router;
            if (router != null) router.Handle(ref eventData);
        }

        // Debug.LogError is safe on any thread.
        static void ReportException(XrStructureType type, Exception e) => Log.Error($"PICO SDK event {type} threw: {e}");
    }
}
