using System;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Common;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>
    /// Play stats (GM-29), plain C#: live notes played, worlds visited, Surges, the deepest loop and the last world; and the
    /// songs' progress (GM-32, GM-33): the learnt songs, the lessons' how-to card, the songs hint and the warm-up. Feeds
    /// the boot scenario (GM-25) and the achievements. <see cref="Changed"/> asks for a save when a song flag changes.
    /// </summary>
    public sealed class ProgressService
    {
        /// <summary>One bit per world, at its ScenarioId's number (the ids have gaps where v1's worlds were).</summary>
        public static readonly int AllVisitedMask = MaskOfAllWorlds();

        /// <summary>LearntMask holds this many songs.</summary>
        public const int MaxSongs = 30;

        readonly ProgressData _data;

        public ProgressService(ProgressData data)
        {
            _data = data ?? new ProgressData();
            if (_data.TotalNotes < 0) _data.TotalNotes = 0;
            _data.VisitedMask &= AllVisitedMask;
            if (_data.SurgesTriggered < 0) _data.SurgesTriggered = 0;
            if (_data.MaxLoopLayers < 0) _data.MaxLoopLayers = 0;
            // A save from before v1's worlds were removed may name one of them: boot into Selva instead.
            if (!Enum.IsDefined(typeof(ScenarioId), _data.LastScenario)) _data.LastScenario = ScenarioId.Selva;
            if (_data.LearntMask < 0) _data.LearntMask = 0;
            _data.MenuOpens = System.Math.Max(0, System.Math.Min(MaxMenuOpens, _data.MenuOpens));
        }

        /// <summary>A song flag changed (GM-32, GM-33): written by SaveService after its debounce.</summary>
        public event Action Changed;

        /// <summary>The stored values (SaveService serializes them as they are).</summary>
        public ProgressData Data => _data;

        public long TotalNotes => _data.TotalNotes;
        public int VisitedMask => _data.VisitedMask;
        public int SurgesTriggered => _data.SurgesTriggered;
        public int MaxLoopLayers => _data.MaxLoopLayers;
        public ScenarioId LastScenario => _data.LastScenario;
        public int LearntMask => _data.LearntMask;
        public bool LessonIntroSeen => _data.LessonIntroSeen;
        public bool SongsHintSeen => _data.SongsHintSeen;
        public bool WarmupDone => _data.WarmupDone;

        /// <summary>UI-16: times the player opened the pause menu with the Menu button (the hint goes after MenuHintOpens).</summary>
        public int MenuOpens => _data.MenuOpens;

        public bool HasVisited(ScenarioId id) => (_data.VisitedMask & (1 << (int)id)) != 0;

        /// <summary>Counts live strikes only; loop playback doesn't add notes.</summary>
        public void RecordStrike(in StrikeEvent strike)
        {
            if (strike.IsPlayer) _data.TotalNotes++;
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

        public bool IsLearnt(int song) => song >= 0 && song < MaxSongs && (_data.LearntMask & (1 << song)) != 0;

        /// <summary>GM-32: song <paramref name="song"/>'s lesson was played through (its LEARNT tag).</summary>
        public void MarkLearnt(int song)
        {
            if (song < 0 || song >= MaxSongs || IsLearnt(song)) return;
            _data.LearntMask |= 1 << song;
            Changed?.Invoke();
        }

        public void MarkLessonIntroSeen()
        {
            if (_data.LessonIntroSeen) return;
            _data.LessonIntroSeen = true;
            Changed?.Invoke();
        }

        public void MarkSongsHintSeen()
        {
            if (_data.SongsHintSeen) return;
            _data.SongsHintSeen = true;
            Changed?.Invoke();
        }

        /// <summary>UI-16: the Menu button opened the pause menu. Saved while it still matters to the hint (up to 99).</summary>
        public void RecordMenuOpen()
        {
            if (_data.MenuOpens >= MaxMenuOpens) return;

            _data.MenuOpens++;
            Changed?.Invoke();
        }

        /// <summary>The count stops here; only the first few matter.</summary>
        public const int MaxMenuOpens = 99;

        /// <summary>GM-33: the tour is over (finished, ended or skipped); it never comes back by itself.</summary>
        public void MarkWarmupDone()
        {
            if (_data.WarmupDone) return;
            _data.WarmupDone = true;
            Changed?.Invoke();
        }

        static int MaskOfAllWorlds()
        {
            int mask = 0;
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId))) mask |= 1 << (int)id;
            return mask;
        }
    }
}
