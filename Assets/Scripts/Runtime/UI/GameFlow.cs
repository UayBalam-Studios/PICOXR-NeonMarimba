using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>The player's place in the session (UI-02 – UI-04).</summary>
    public enum FlowState
    {
        /// <summary>First launch: the safety notice.</summary>
        Safety,

        /// <summary>The height setup (UI-03): strikes are off; the instrument appears once it's placed.</summary>
        HeightSetup,

        Play,
    }

    /// <summary>
    /// The session flow, plain C#: Safety → HeightSetup → Play on the first launch; later launches start in Play in the
    /// last world (GM-25). The first run plays straight into Selva Lacandona: the worlds are chosen from Pause › Choose a
    /// world and with B/Y (PRD v2.1), never as a first-run step. The first state is known at construction, so views can
    /// read it in Start in any order.
    /// </summary>
    public sealed class GameFlow
    {
        readonly SettingsModel _settings;
        readonly ProgressService _progress;

        public GameFlow(SettingsModel settings, ProgressService progress, bool offersWorldSelect = true)
        {
            _settings = settings;
            _progress = progress;
            OffersWorldSelect = offersWorldSelect;
            State = !settings.SafetyNoticeSeen ? FlowState.Safety
                : !settings.CalibrationDone ? FlowState.HeightSetup
                : FlowState.Play;
        }

        /// <summary>Raised with the old and new state.</summary>
        public event Action<FlowState, FlowState> StateChanged;

        public FlowState State { get; private set; }

        /// <summary>More than one world ships, so the select panel and world switching exist.</summary>
        public bool OffersWorldSelect { get; }

        /// <summary>The world to boot into: the last one played (SynthHorizon on first run, which ScenarioService replaces with its boot world).</summary>
        public ScenarioId BootScenario => _progress.LastScenario;

        /// <summary>Play input (instrument moves, quick switch, looper) is live only in Play.</summary>
        public bool AllowsPlayInput => State == FlowState.Play;

        /// <summary>Continue on the safety notice (UI-02), with the Calm visuals toggle's value.</summary>
        public void AcceptSafety(bool useCalm)
        {
            if (State != FlowState.Safety) return;

            if (useCalm) _settings.Reactivity = ReactivityLevel.Calm;
            _settings.SafetyNoticeSeen = true;
            GoTo(_settings.CalibrationDone ? FlowState.Play : FlowState.HeightSetup);
        }

        /// <summary>Pause → Adjust instrument (UI-03).</summary>
        public void BeginAdjust()
        {
            if (State == FlowState.Play) GoTo(FlowState.HeightSetup);
        }

        /// <summary>The marimba was placed (UI-03); needs a play height.</summary>
        public bool CompleteHeightSetup()
        {
            if (State != FlowState.HeightSetup || !_settings.HasPlayHeight) return false;

            _settings.CalibrationDone = true;
            GoTo(FlowState.Play);
            return true;
        }

        void GoTo(FlowState next)
        {
            if (next == State) return;

            FlowState previous = State;
            State = next;
            StateChanged?.Invoke(previous, next);
        }
    }
}
