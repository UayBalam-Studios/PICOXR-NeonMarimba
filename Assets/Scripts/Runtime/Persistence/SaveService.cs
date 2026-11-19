using UayBalam.NeonMarimba.Scenarios.Common;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>
    /// When the save is written (§5.6), plain C#:
    /// - a settings change or a song flag (GM-32, GM-33), once no further change has come for the debounce time (stepper
    ///   presses become one write);
    /// - a scenario switch, at once;
    /// - a pause, at once (on Android the app is suspended right after);
    /// - every period while playing, only if TotalNotes changed since the last write;
    /// - <see cref="Flush"/> (quitting).
    /// Ticking allocates nothing; only a write does.
    /// </summary>
    public sealed class SaveService
    {
        readonly ISaveStorage _storage;
        readonly SettingsModel _settings;
        readonly ProgressService _progress;
        readonly float _debounceSeconds;
        readonly float _periodSeconds;
        readonly SaveData _snapshot;
        float _sinceChange = -1f; // −1: no unsaved settings change
        float _sincePeriodic;
        long _savedNotes;

        public SaveService(ISaveStorage storage, SettingsModel settings, ProgressService progress, float debounceSeconds, float periodSeconds)
        {
            _storage = storage;
            _settings = settings;
            _progress = progress;
            _debounceSeconds = debounceSeconds;
            _periodSeconds = periodSeconds;
            _snapshot = new SaveData { Settings = settings.Data, Progress = progress.Data };
            _savedNotes = progress.TotalNotes;
            _settings.Changed += OnSettingChanged;
            _progress.Changed += OnProgressChanged;
        }

        public int WriteCount { get; private set; }

        public bool HasPendingChanges => _sinceChange >= 0f || _progress.TotalNotes != _savedNotes;

        public void Tick(float dt, bool playing)
        {
            if (_sinceChange >= 0f)
            {
                _sinceChange += dt;
                if (_sinceChange >= _debounceSeconds) Write();
            }

            if (!playing) return;

            _sincePeriodic += dt;
            if (_sincePeriodic < _periodSeconds) return;

            _sincePeriodic = 0f;
            if (_progress.TotalNotes != _savedNotes) Write();
        }

        /// <summary>Records the new world (GM-29) and writes.</summary>
        public void OnScenarioSwitched(ScenarioId id)
        {
            _progress.RecordScenario(id);
            Write();
        }

        public void OnPauseChanged(bool paused)
        {
            if (paused) Write();
        }

        /// <summary>Writes anything unsaved (quitting).</summary>
        public void Flush()
        {
            if (HasPendingChanges) Write();
        }

        public void Write()
        {
            _sinceChange = -1f;
            _savedNotes = _progress.TotalNotes;
            _storage.Write(SaveSerializer.ToJson(_snapshot));
            WriteCount++;
        }

        void OnSettingChanged(SettingField field) => _sinceChange = 0f;

        /// <summary>A song flag (GM-32, GM-33): written after the same debounce as a settings change.</summary>
        void OnProgressChanged() => _sinceChange = 0f;
    }
}
