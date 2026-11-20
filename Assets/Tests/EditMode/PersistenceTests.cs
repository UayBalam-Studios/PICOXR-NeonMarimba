using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class SaveSerializerTests
    {
        TestConfigs _configs;

        [SetUp]
        public void SetUp() => _configs = new TestConfigs();

        [TearDown]
        public void TearDown() => _configs.Dispose();

        [Test]
        public void RoundTrip_Equal()
        {
            SaveData saved = _configs.Rules.CreateDefaultSave();
            saved.Settings.Range = RangePreset.Concert;
            saved.Settings.MalletHardness = MalletHardness.Hard;
            saved.Settings.MalletAngleDeg = 30f;
            saved.Settings.PlayHeight = 0.94f;
            saved.Settings.Distance = 0.375f;
            saved.Settings.NoteLabels = NoteLabelMode.Solfege;
            saved.Settings.ScaleHighlight = true;
            saved.Settings.ScaleRoot = 9;
            saved.Settings.ScaleType = ScaleType.Blues;
            saved.Settings.Reactivity = ReactivityLevel.Calm;
            saved.Settings.ReverbEnabled = false;
            saved.Settings.MasterStep = 3;
            saved.Settings.DominantHand = Handedness.Left;
            saved.Settings.SafetyNoticeSeen = true;
            saved.Settings.CalibrationDone = true;
            saved.Progress.TotalNotes = 123456789012L;
            saved.Progress.VisitedMask = 0b10110;
            saved.Progress.SurgesTriggered = 7;
            saved.Progress.MaxLoopLayers = 3;
            saved.Progress.LastScenario = ScenarioId.Selva;

            string json = SaveSerializer.ToJson(saved);
            SaveData loaded = SaveSerializer.FromJson(json, _configs.Rules.CreateDefaultSave(), out LoadStatus status);

            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(json, SaveSerializer.ToJson(loaded), "every field survives the round trip");
            Assert.AreEqual(ScenarioId.Selva, loaded.Progress.LastScenario);
            Assert.AreEqual(0.94f, loaded.Settings.PlayHeight);
        }

        [Test]
        public void CorruptJson_DefaultsAndBackup()
        {
            var storage = new MemorySaveStorage { Json = "{\"Version\":1,\"Settings\":{\"Range\":" };
            SaveData defaults = _configs.Rules.CreateDefaultSave();
            string expected = SaveSerializer.ToJson(defaults);

            SaveData loaded = SaveSerializer.Load(storage, defaults, out LoadStatus status);

            Assert.AreEqual(LoadStatus.Corrupt, status);
            Assert.AreEqual(expected, SaveSerializer.ToJson(loaded), "defaults are used");
            Assert.AreEqual(1, storage.Backups);
            Assert.AreEqual("{\"Version\":1,\"Settings\":{\"Range\":", storage.Backup, "the unreadable file is kept");
        }

        [Test]
        public void UnknownVersion_DefaultsAndBackup()
        {
            SaveData future = _configs.Rules.CreateDefaultSave();
            future.Version = 2;
            future.Settings.Range = RangePreset.Compact;
            var storage = new MemorySaveStorage { Json = SaveSerializer.ToJson(future) };
            SaveData defaults = _configs.Rules.CreateDefaultSave();

            SaveData loaded = SaveSerializer.Load(storage, defaults, out LoadStatus status);

            Assert.AreEqual(LoadStatus.UnknownVersion, status);
            Assert.AreEqual(_configs.Instrument.RangeDefault, loaded.Settings.Range);
            Assert.AreEqual(1, storage.Backups);
            Assert.AreEqual(storage.Json, storage.Backup);
        }

        [Test]
        public void MissingField_Default()
        {
            // Defaults that differ from SettingsData's own field initializers, so "kept the default" is observable.
            _configs.Looper.BpmDefault = 120;
            _configs.Placement.DistanceDefault = 0.40f;

            SaveData saved = _configs.Rules.CreateDefaultSave();
            saved.Settings.BpmLast = 90;
            saved.Settings.Distance = 0.25f;
            saved.Settings.MasterStep = 4;
            string json = SaveSerializer.ToJson(saved);
            json = Regex.Replace(json, "\\s*\"BpmLast\": 90,", string.Empty);
            json = Regex.Replace(json, "\\s*\"Distance\": 0\\.25,", string.Empty);
            StringAssert.DoesNotContain("BpmLast", json);
            StringAssert.DoesNotContain("Distance", json);

            SaveData loaded = SaveSerializer.FromJson(json, _configs.Rules.CreateDefaultSave(), out LoadStatus status);

            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(120, loaded.Settings.BpmLast, "a missing field keeps its first-run default");
            Assert.AreEqual(0.40f, loaded.Settings.Distance, 1e-5f);
            Assert.AreEqual(4, loaded.Settings.MasterStep, "present fields still load");
        }
    }

    public class SettingsModelTests
    {
        TestConfigs _configs;
        SettingsModel _settings;
        List<SettingField> _events;

        [SetUp]
        public void SetUp()
        {
            _configs = new TestConfigs();
            _settings = new SettingsModel(null, _configs.Rules);
            _events = new List<SettingField>();
            _settings.Changed += _events.Add;
        }

        [TearDown]
        public void TearDown() => _configs.Dispose();

        [Test]
        public void SameValue_NoEvent()
        {
            _settings.Range = _settings.Range;
            _settings.MasterStep = _settings.MasterStep;
            _settings.ReverbEnabled = _settings.ReverbEnabled;
            Assert.IsEmpty(_events);

            _settings.PlayHeight = 0.94f;
            _events.Clear();
            _settings.PlayHeight = 0.9402f; // rounds to the same millimeter
            _settings.Distance = _settings.Distance + 0.004f; // snaps back to the same 0.025 step
            _settings.MasterStep = 42; // clamps to 10...
            _events.Clear();
            _settings.MasterStep = 11; // ...and clamps to 10 again
            Assert.IsEmpty(_events);
        }

        [Test]
        public void NewValue_OneEvent()
        {
            _settings.MasterStep = 5;
            CollectionAssert.AreEqual(new[] { SettingField.MasterStep }, _events);
            Assert.AreEqual(5, _settings.MasterStep);

            _events.Clear();
            _settings.Range = RangePreset.Compact;
            _settings.ScaleRoot = 13; // wraps to C#
            CollectionAssert.AreEqual(new[] { SettingField.Range, SettingField.ScaleRoot }, _events);
            Assert.AreEqual(1, _settings.ScaleRoot);
        }
    }

    public class SaveServiceTests
    {
        TestConfigs _configs;
        MemorySaveStorage _storage;
        SettingsModel _settings;
        ProgressService _progress;
        SaveService _save;

        [SetUp]
        public void SetUp()
        {
            _configs = new TestConfigs();
            _storage = new MemorySaveStorage();
            _settings = new SettingsModel(null, _configs.Rules);
            _progress = new ProgressService(null);
            _save = new SaveService(_storage, _settings, _progress, 0.5f, 60f);
        }

        [TearDown]
        public void TearDown() => _configs.Dispose();

        [Test]
        public void SettingChange_Writes()
        {
            _settings.MasterStep = 3;
            _save.Tick(0.2f, true);
            Assert.AreEqual(0, _storage.Writes, "waits for the debounce");

            _settings.MasterStep = 2; // another press restarts the wait
            _save.Tick(0.4f, true);
            Assert.AreEqual(0, _storage.Writes);

            _save.Tick(0.2f, true);
            Assert.AreEqual(1, _storage.Writes, "one write for both presses");
            StringAssert.Contains("\"MasterStep\": 2", _storage.Json);

            _save.Tick(5f, true);
            Assert.AreEqual(1, _storage.Writes, "nothing new to write");
        }

        [Test]
        public void ScenarioSwitch_Writes()
        {
            _save.OnScenarioSwitched(ScenarioId.Pakal);
            Assert.AreEqual(1, _storage.Writes);
            Assert.AreEqual(ScenarioId.Pakal, _progress.LastScenario);
            StringAssert.Contains("\"LastScenario\": 5", _storage.Json);
        }

        [Test]
        public void Pause_Writes()
        {
            _save.OnPauseChanged(true);
            Assert.AreEqual(1, _storage.Writes, "written at once: the app may be suspended next");

            _save.OnPauseChanged(false);
            Assert.AreEqual(1, _storage.Writes, "resuming doesn't write");
        }

        [Test]
        public void Periodic60s_OnlyIfNotesChanged()
        {
            _save.Tick(61f, true);
            Assert.AreEqual(0, _storage.Writes, "no new notes");

            _progress.RecordStrike(Strike(false));
            _save.Tick(30f, true);
            Assert.AreEqual(0, _storage.Writes);
            _save.Tick(100f, false);
            Assert.AreEqual(0, _storage.Writes, "the period only runs while playing");
            _save.Tick(31f, true);
            Assert.AreEqual(1, _storage.Writes);
            StringAssert.Contains("\"TotalNotes\": 1", _storage.Json);

            _save.Tick(61f, true);
            Assert.AreEqual(1, _storage.Writes, "unchanged since the last write");
        }

        static StrikeEvent Strike(bool fromLoop) => new StrikeEvent(60, 0, 0.5f, Hand.Right, Vector3.zero, 0f, fromLoop);
    }

    public class ProgressServiceTests
    {
        [Test]
        public void Visited_Mask()
        {
            var progress = new ProgressService(null);
            progress.RecordScenario(ScenarioId.Pakal);
            progress.RecordScenario(ScenarioId.Pakal);

            Assert.AreEqual(1 << 5, progress.VisitedMask);
            Assert.AreEqual(ScenarioId.Pakal, progress.LastScenario);
            Assert.IsTrue(progress.HasVisited(ScenarioId.Pakal));
            Assert.IsFalse(progress.HasVisited(ScenarioId.Selva));
        }

        [Test]
        public void RemovedWorlds_DroppedOnLoad()
        {
            // A save from before v1's worlds were removed: Synth Horizon (0) last, Abyss (1) and Celestial (4) visited.
            var old = new ProgressData { LastScenario = (ScenarioId)0, VisitedMask = (1 << 0) | (1 << 1) | (1 << 3) | (1 << 4) };
            var progress = new ProgressService(old);
            Assert.AreEqual(ScenarioId.Selva, progress.LastScenario, "boots into Selva instead");
            Assert.AreEqual(1 << 3, progress.VisitedMask, "only the worlds that remain stay visited");
            Assert.AreEqual((1 << 3) | (1 << 5) | (1 << 6), ProgressService.AllVisitedMask, "one bit per world, at its id");
        }

        [Test]
        public void Pakal_RecordedAndKept()
        {
            var progress = new ProgressService(null);
            progress.RecordScenario(ScenarioId.Pakal);

            var reloaded = new ProgressService(progress.Data);
            Assert.AreEqual(ScenarioId.Pakal, reloaded.LastScenario, "the last world survives the load's range checks");
            Assert.IsTrue(reloaded.HasVisited(ScenarioId.Pakal));
        }

        [Test]
        public void Kiosco_RecordedAndKept()
        {
            var progress = new ProgressService(null);
            progress.RecordScenario(ScenarioId.Kiosco);

            var reloaded = new ProgressService(progress.Data);
            Assert.AreEqual(ScenarioId.Kiosco, reloaded.LastScenario, "the third world survives the load's range checks");
            Assert.IsTrue(reloaded.HasVisited(ScenarioId.Kiosco));
        }

        [Test]
        public void TotalNotes_LiveOnly()
        {
            var progress = new ProgressService(null);
            progress.RecordStrike(new StrikeEvent(60, 0, 0.5f, Hand.Left, Vector3.zero, 0f));
            progress.RecordStrike(new StrikeEvent(62, 2, 0.5f, Hand.Right, Vector3.zero, 0f));
            progress.RecordStrike(new StrikeEvent(64, 4, 0.5f, Hand.Right, Vector3.zero, 0f, true));
            Assert.AreEqual(2, progress.TotalNotes, "loop playback doesn't count");
        }

        [Test]
        public void Surges_Counted()
        {
            var progress = new ProgressService(null);
            progress.RecordSurge();
            progress.RecordSurge();
            progress.RecordLoopLayers(3);
            progress.RecordLoopLayers(2);
            Assert.AreEqual(2, progress.SurgesTriggered);
            Assert.AreEqual(3, progress.MaxLoopLayers, "keeps the deepest loop");
        }
    }
}
