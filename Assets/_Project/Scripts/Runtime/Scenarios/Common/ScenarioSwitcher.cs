using System;
using System.Collections.Generic;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    public enum SwitchPhase
    {
        Idle,
        FadingOut,
        Unloading,
        Loading,
        Applying,
        FadingIn,
    }

    /// <summary>The visible side of a switch: fades, applying a definition, the title card (GM-25, UI-09).</summary>
    public interface IScenarioTransition
    {
        void FadeOut(float seconds, Action done);
        void FadeIn(float seconds, Action done);

        /// <summary>Palette, reverb preset, ambience crossfade, ripple reset.</summary>
        void Apply(ScenarioId id);

        void ShowTitle(ScenarioId id);
    }

    /// <summary>
    /// Scenario switching (GM-25), plain C#: Idle → FadingOut → Unloading → Loading → Applying → FadingIn → Idle.
    /// Requests while a switch is in progress are ignored; a switch to the current scenario doesn't reload.
    /// Next/Previous wrap around the scenarios available in this build. Records which scenarios were visited.
    /// </summary>
    public sealed class ScenarioSwitcher
    {
        readonly IReadOnlyList<ScenarioId> _available;
        readonly Func<ScenarioId, string> _sceneName;
        readonly IScenarioLoader _loader;
        readonly IScenarioTransition _transition;
        readonly float _fadeOutSeconds;
        readonly float _fadeInSeconds;
        ScenarioId _target;

        public ScenarioSwitcher(IReadOnlyList<ScenarioId> available, Func<ScenarioId, string> sceneName, IScenarioLoader loader,
            IScenarioTransition transition, float fadeOutSeconds, float fadeInSeconds)
        {
            if (available == null || available.Count == 0) throw new ArgumentException("No scenarios available.", nameof(available));

            _available = available;
            _sceneName = sceneName;
            _loader = loader;
            _transition = transition;
            _fadeOutSeconds = fadeOutSeconds;
            _fadeInSeconds = fadeInSeconds;
        }

        /// <summary>Raised when a new scenario is loaded and applied (before its fade-in).</summary>
        public event Action<ScenarioId> Changed;

        public bool HasCurrent { get; private set; }
        public ScenarioId Current { get; private set; }
        public SwitchPhase Phase { get; private set; }
        public bool IsBusy => Phase != SwitchPhase.Idle;

        /// <summary>Bit per visited ScenarioId (GM-29).</summary>
        public int VisitedMask { get; private set; }

        public IReadOnlyList<ScenarioId> Available => _available;

        /// <summary>First load at boot: no fade-out or unload (the screen starts black).</summary>
        public bool Boot(ScenarioId id)
        {
            if (IsBusy || HasCurrent) return false;

            _target = id;
            BeginLoad();
            return true;
        }

        /// <summary>Starts a switch. Returns false while busy, or for the current scenario (nothing to reload).</summary>
        public bool SwitchTo(ScenarioId id)
        {
            if (IsBusy) return false;
            if (!HasCurrent) return Boot(id);
            if (id == Current) return false;

            _target = id;
            Phase = SwitchPhase.FadingOut;
            _transition.FadeOut(_fadeOutSeconds, OnFadedOut);
            return true;
        }

        public bool Next() => SwitchTo(Step(+1));

        public bool Previous() => SwitchTo(Step(-1));

        /// <summary>The scenario <paramref name="direction"/> steps from the current one, wrapping around.</summary>
        public ScenarioId Step(int direction)
        {
            int count = _available.Count;
            int index = 0;
            for (int i = 0; i < count; i++)
            {
                if (_available[i] == Current) index = i;
            }

            int next = ((index + direction) % count + count) % count;
            return _available[next];
        }

        void OnFadedOut()
        {
            Phase = SwitchPhase.Unloading;
            _loader.Unload(_sceneName(Current), BeginLoad);
        }

        void BeginLoad()
        {
            Phase = SwitchPhase.Loading;
            _loader.Load(_sceneName(_target), OnLoaded);
        }

        void OnLoaded()
        {
            Phase = SwitchPhase.Applying;
            Current = _target;
            HasCurrent = true;
            VisitedMask |= 1 << (int)_target;
            _transition.Apply(_target);
            Changed?.Invoke(_target);

            Phase = SwitchPhase.FadingIn;
            _transition.FadeIn(_fadeInSeconds, OnFadedIn);
        }

        void OnFadedIn()
        {
            Phase = SwitchPhase.Idle;
            _transition.ShowTitle(Current);
        }
    }
}
