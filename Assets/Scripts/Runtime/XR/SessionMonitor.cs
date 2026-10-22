using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.XR;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Feeds focus, application pause and HMD presence into <see cref="SessionState"/> (XR-09).
    /// HMD presence: the PICO SDK's UserPresenceChangedAction when it fires (it can arrive on a native thread, so it
    /// is applied in Update); otherwise the head device's CommonUsages.userPresence when the provider reports it.
    /// </summary>
    public sealed class SessionMonitor : MonoBehaviour
    {
        const int NoPicoEvent = -1;

        SessionState _state;
        InputDevice _head;
        bool _presenceReported;
        bool _presenceLogged;
        volatile int _picoPresence = NoPicoEvent; // 0 removed, 1 present
        bool _picoPresenceSeen;

        void Start()
        {
            _state = GameServices.Registry.Get<SessionState>();
            Application.focusChanged += OnFocusChanged;
            PXR_Plugin.System.UserPresenceChangedAction += OnPicoUserPresenceChanged;
        }

        void OnDestroy()
        {
            Application.focusChanged -= OnFocusChanged;
            PXR_Plugin.System.UserPresenceChangedAction -= OnPicoUserPresenceChanged;
        }

        void OnApplicationPause(bool paused)
        {
            _state?.SetFocusLost(paused);
        }

        void Update()
        {
            int picoPresence = _picoPresence;
            if (picoPresence != NoPicoEvent)
            {
                _picoPresence = NoPicoEvent;
                if (!_picoPresenceSeen)
                {
                    Log.Info("HMD presence from PXR_Plugin.System.UserPresenceChangedAction.");
                    _picoPresenceSeen = true;
                }

                _state.SetHmdRemoved(picoPresence == 0);
            }

            if (_picoPresenceSeen) return; // the PICO event is authoritative once it has fired

            if (!_head.isValid)
            {
                _head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                if (!_head.isValid) return;
            }

            if (_head.TryGetFeatureValue(CommonUsages.userPresence, out bool present))
            {
                if (!_presenceLogged)
                {
                    Log.Info($"HMD '{_head.name}' reports userPresence (present = {present}).");
                    _presenceLogged = true;
                }

                _presenceReported = true;
                _state.SetHmdRemoved(!present);
            }
            else if (!_presenceLogged)
            {
                Log.Warning($"HMD '{_head.name}' doesn't report CommonUsages.userPresence; HMD removal relies on the " +
                            "PICO UserPresenceChangedAction event and focus loss.");
                _presenceLogged = true;
            }
        }

        /// <summary>True once the head device has reported userPresence at least once.</summary>
        public bool PresenceReported => _presenceReported;

        void OnFocusChanged(bool hasFocus) => _state.SetFocusLost(!hasFocus);

        void OnPicoUserPresenceChanged(bool present) => _picoPresence = present ? 1 : 0;
    }
}
