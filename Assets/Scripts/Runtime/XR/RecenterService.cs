using System.Collections.Generic;
using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;
using UnityEngine.XR;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// System recenter (XR-08): re-places the instrument in front of the camera and recomputes the seated offset.
    /// Listens to XRInputSubsystem.trackingOriginUpdated on every active input subsystem and to the PICO SDK's
    /// PXR_Plugin.System.RecenterSuccess (R5; the PICO event can arrive on a native thread, so it is handled in Update).
    /// </summary>
    public sealed class RecenterService : MonoBehaviour
    {
        readonly List<XRInputSubsystem> _subsystems = new List<XRInputSubsystem>();
        readonly List<XRInputSubsystem> _subscribed = new List<XRInputSubsystem>();

        InstrumentAnchor _anchor;
        ComfortApplier _comfort;
        bool _loggedFirst;
        volatile bool _picoRecenterPending;

        void Start()
        {
            _anchor = GameServices.Registry.Get<InstrumentAnchor>();
            GameServices.Registry.TryGet(out _comfort);
            PXR_Plugin.System.RecenterSuccess += OnPicoRecenter;
            Subscribe();
        }

        void OnDestroy()
        {
            PXR_Plugin.System.RecenterSuccess -= OnPicoRecenter;
            foreach (XRInputSubsystem subsystem in _subscribed)
            {
                if (subsystem != null) subsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
            }

            _subscribed.Clear();
        }

        void Update()
        {
            if (_picoRecenterPending)
            {
                _picoRecenterPending = false;
                HandleRecenter();
            }

            // Input subsystems can start after this component; pick them up once they exist.
            if (_subscribed.Count == 0) Subscribe();
        }

        void OnPicoRecenter() => _picoRecenterPending = true;

        void Subscribe()
        {
            SubsystemManager.GetSubsystems(_subsystems);
            foreach (XRInputSubsystem subsystem in _subsystems)
            {
                if (!subsystem.running || _subscribed.Contains(subsystem)) continue;

                subsystem.trackingOriginUpdated += OnTrackingOriginUpdated;
                _subscribed.Add(subsystem);
                Log.Info($"RecenterService listening to {subsystem.subsystemDescriptor.id}.");
            }
        }

        /// <summary>Also called by a PICO SDK recenter event if trackingOriginUpdated doesn't fire (R5).</summary>
        public void HandleRecenter()
        {
            if (!_loggedFirst)
            {
                Log.Info("System recenter received.");
                _loggedFirst = true;
            }

            _comfort?.ApplySeatedOffset();
            _anchor.PlaceInFront();
        }

        void OnTrackingOriginUpdated(XRInputSubsystem subsystem) => HandleRecenter();
    }
}
