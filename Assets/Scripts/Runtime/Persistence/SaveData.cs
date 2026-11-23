using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Scenarios.Common;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>The save file (§5.6, TECH-08), serialized with JsonUtility. Loops aren't saved.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int Version = SaveSerializer.CurrentVersion;
        public SettingsData Settings = new SettingsData();
        public ProgressData Progress = new ProgressData();
    }

    /// <summary>Every option the player can change (§5.6). First-run values come from <see cref="SettingsRules"/>.</summary>
    [Serializable]
    public sealed class SettingsData
    {
        public RangePreset Range = RangePreset.Standard;
        public MalletHardness MalletHardness = MalletHardness.Soft;
        public float MalletAngleDeg = 20f;

        /// <summary>Camera Offset space (m); −1 = not set yet (GM-03 picks one).</summary>
        public float PlayHeight = -1f;

        public float Distance = 0.30f;
        public NoteLabelMode NoteLabels = NoteLabelMode.Off;
        public bool ScaleHighlight;
        public int ScaleRoot;
        public ScaleType ScaleType = ScaleType.MajorPentatonic;
        public ReactivityLevel Reactivity = ReactivityLevel.Standard;
        public bool ReverbEnabled = true;
        public int MasterStep = 8;
        public int InstrumentStep = 10;
        public int AmbienceStep = 6;
        public int ClicksStep = 6;
        public bool HapticsEnabled = true;
        public bool SeatedMode;
        public Handedness DominantHand = Handedness.Right;
        public int BpmLast = 100;
        public bool SafetyNoticeSeen;
        public bool CalibrationDone;

        /// <summary>Development builds only: the reactive debug panel (not in §5.6; recorded in PROGRESS.md).</summary>
        public bool ReactiveDebug;

        /// <summary>UI-18: the UI language; System (a save from before reads so) follows the headset's.</summary>
        public GameLanguage Language = GameLanguage.System;

        public SettingsData Clone() => (SettingsData)MemberwiseClone();
    }

    /// <summary>Stats (GM-29).</summary>
    [Serializable]
    public sealed class ProgressData
    {
        /// <summary>Live strikes only; loop playback doesn't count.</summary>
        public long TotalNotes;

        /// <summary>One bit per ScenarioId.</summary>
        public int VisitedMask;

        public int SurgesTriggered;
        public int MaxLoopLayers;
        public ScenarioId LastScenario = ScenarioId.Selva;

        /// <summary>GM-32: one bit per song (DemoConfig.Songs order) whose lesson was played through.</summary>
        public int LearntMask;

        /// <summary>GM-32: the lessons' how-to card was shown (or the warm-up taught it).</summary>
        public bool LessonIntroSeen;

        /// <summary>GM-32: the notice "Learn a song · Pause › Songs" was shown (or the warm-up pointed there).</summary>
        public bool SongsHintSeen;

        /// <summary>GM-33: the first-run tour was finished, ended or skipped.</summary>
        public bool WarmupDone;

        /// <summary>UI-16: times the Menu button opened the pause menu (a save from before loads with 0: the hint shows again).</summary>
        public int MenuOpens;

        public ProgressData Clone() => (ProgressData)MemberwiseClone();
    }
}
