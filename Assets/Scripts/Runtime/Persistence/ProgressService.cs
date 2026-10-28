using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Common;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>
    /// Play stats (GM-29), plain C#: live notes played, worlds visited, Surges, the deepest loop and the last world.
    /// Feeds the boot scenario (GM-25) and, in Phase 9, the achievements.
    /// </summary>
    public sealed class ProgressService
    {
        public const int ScenarioCount = (int)ScenarioId.Pakal + 1;
        public const int AllVisitedMask = (1 << ScenarioCount) - 1;

        readonly ProgressData _data;

        public ProgressService(ProgressData data)
        {
            _data = data ?? new ProgressData();
            if (_data.TotalNotes < 0) _data.TotalNotes = 0;
            _data.VisitedMask &= AllVisitedMask;
            if (_data.SurgesTriggered < 0) _data.SurgesTriggered = 0;
            if (_data.MaxLoopLayers < 0) _data.MaxLoopLayers = 0;
            if ((int)_data.LastScenario < 0 || (int)_data.LastScenario >= ScenarioCount) _data.LastScenario = ScenarioId.SynthHorizon;
        }

        /// <summary>The stored values (SaveService serializes them as they are).</summary>
        public ProgressData Data => _data;

        public long TotalNotes => _data.TotalNotes;
        public int VisitedMask => _data.VisitedMask;
        public int SurgesTriggered => _data.SurgesTriggered;
        public int MaxLoopLayers => _data.MaxLoopLayers;
        public ScenarioId LastScenario => _data.LastScenario;

        public bool HasVisited(ScenarioId id) => (_data.VisitedMask & (1 << (int)id)) != 0;

        /// <summary>Counts live strikes only; loop playback doesn't add notes.</summary>
        public void RecordStrike(in StrikeEvent strike)
        {
            if (!strike.FromLoop) _data.TotalNotes++;
        }

        public void RecordScenario(ScenarioId id)
        {
            _data.VisitedMask |= 1 << (int)id;
            _data.LastScenario = id;
        }

        public void RecordSurge() => _data.SurgesTriggered++;

        public void RecordLoopLayers(int layers)
        {
            if (layers > _data.MaxLoopLayers) _data.MaxLoopLayers = layers;
        }
    }
}
