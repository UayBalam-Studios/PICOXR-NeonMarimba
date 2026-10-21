using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>
    /// Feeds play events into <see cref="ProgressService"/> and <see cref="SaveService"/> (GM-29, §5.6): live strikes,
    /// Surges, scenario switches and pauses, plus the save timer and a final write when the app goes to the background
    /// or quits. Lives on Bootstrap/GameServices.
    /// </summary>
    public sealed class PersistenceDriver : MonoBehaviour
    {
        ProgressService _progress;
        SaveService _save;
        SessionState _session;
        StrikeBus _bus;
        ScenarioService _scenarios;
        ReactiveGlobals _reactive;

        void Start()
        {
            if (!GameServices.Registry.TryGet(out _progress) || !GameServices.Registry.TryGet(out _save))
            {
                enabled = false;
                return;
            }

            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
            if (GameServices.Registry.TryGet(out _session)) _session.Changed += OnSessionChanged;
            if (GameServices.Registry.TryGet(out _scenarios)) _scenarios.ScenarioChanged += OnScenarioChanged;
            if (GameServices.Registry.TryGet(out _reactive)) _reactive.Surge.SurgeStarted += OnSurgeStarted;
            Application.quitting += OnQuitting;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_scenarios != null) _scenarios.ScenarioChanged -= OnScenarioChanged;
            if (_reactive != null) _reactive.Surge.SurgeStarted -= OnSurgeStarted;
            Application.quitting -= OnQuitting;
        }

        void Update()
        {
            bool playing = _session == null || !_session.IsPaused;
            _save.Tick(Time.unscaledDeltaTime, playing);
        }

        void OnApplicationPause(bool paused)
        {
            // Android may kill a backgrounded app without another frame: write anything pending now.
            if (paused) _save?.Flush();
        }

        void OnStruck(StrikeEvent strike) => _progress.RecordStrike(strike);

        void OnSurgeStarted() => _progress.RecordSurge();

        void OnScenarioChanged(ScenarioDefinition definition) => _save.OnScenarioSwitched(definition.Id);

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (previous == PauseReason.None && next != PauseReason.None) _save.OnPauseChanged(true);
        }

        void OnQuitting() => _save.Flush();
    }
}
