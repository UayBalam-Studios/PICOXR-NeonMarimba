using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Scenario switching adapter (GM-25): owns a <see cref="ScenarioSwitcher"/> over the shipping scenarios whose
    /// scenes are in this build (PRD v2.0: Selva Lacandona only, so switching is inactive), and performs its transition: the black fade, applying the definition (palette, ripples, reverb
    /// preset, ambience crossfade) and the title card. The instrument keeps sounding throughout. Registered in the
    /// service registry; GameBootstrap boots the first scenario through it.
    /// </summary>
    public sealed class ScenarioService : MonoBehaviour, IScenarioTransition
    {
        [SerializeField] ScenarioCatalog _catalog;
        [SerializeField] ComfortConfig _comfort;
        [SerializeField] ScreenFade _fade;
        [SerializeField] AmbiencePlayer _ambience;
        [SerializeField] ReverbController _reverb;
        [SerializeField] TitleCardView _titleCard;

        [Tooltip("Booted when the saved last scenario isn't a shipping scenario in this build.")]
        [SerializeField] ScenarioId _bootScenario = ScenarioId.Selva;

        readonly List<ScenarioId> _available = new List<ScenarioId>();
        ScenarioSwitcher _switcher;
        ReactiveGlobals _reactive;

        /// <summary>Raised when a scenario is loaded and applied.</summary>
        public event Action<ScenarioDefinition> ScenarioChanged;

        public ScenarioSwitcher Switcher => _switcher;

        public ScenarioDefinition Current => _switcher.HasCurrent ? _catalog.Get(_switcher.Current) : null;

        public bool IsSwitching => _switcher.IsBusy;

        /// <summary>Whether <paramref name="id"/> ships and its scene is in this build.</summary>
        public bool IsAvailable(ScenarioId id) => _available.Contains(id);

        void Awake()
        {
            foreach (ScenarioDefinition definition in _catalog.Scenarios)
            {
                if (definition != null && definition.Shipping && Application.CanStreamedLevelBeLoaded(definition.SceneName))
                {
                    _available.Add(definition.Id);
                }
            }

            if (_available.Count == 0)
            {
                Log.Error("No scenario scenes are in this build.");
                _available.Add(_bootScenario);
            }

            _switcher = new ScenarioSwitcher(_available, id => _catalog.Get(id).SceneName, new SceneScenarioLoader(), this,
                _comfort.SceneFadeOutSeconds, _comfort.SceneFadeInSeconds);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<ScenarioService>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out ScenarioService current) && current == this)
            {
                GameServices.Registry.Unregister<ScenarioService>();
            }
        }

        /// <summary>Loads <paramref name="scenario"/> (the saved last world, GM-25) behind a black screen and fades in.</summary>
        public void Boot(ScenarioId scenario)
        {
            GameServices.Registry.TryGet(out _reactive);
            _fade.FadeTo(1f, 0f);
            ScenarioId boot = _available.Contains(scenario) ? scenario
                : _available.Contains(_bootScenario) ? _bootScenario
                : _available[0];
            _switcher.Boot(boot);
        }

        public bool SwitchTo(ScenarioId id) => _switcher.SwitchTo(id);

        public bool Next() => _switcher.Next();

        public bool Previous() => _switcher.Previous();

        // ---------------------------------------------------------------- IScenarioTransition

        public void FadeOut(float seconds, Action done) => _fade.FadeTo(1f, seconds, done);

        public void FadeIn(float seconds, Action done) => _fade.FadeTo(0f, seconds, done);

        public void Apply(ScenarioId id)
        {
            ScenarioDefinition definition = _catalog.Get(id);
            if (_reactive == null) GameServices.Registry.TryGet(out _reactive);
            _reactive?.ApplyScenario(definition);
            _reverb.SetPreset(definition.ReverbPreset);
            _ambience.CrossfadeTo(definition.AmbienceClip, definition.AmbienceDb);
            ScenarioChanged?.Invoke(definition);
        }

        public void ShowTitle(ScenarioId id) => _titleCard.Show(_catalog.Get(id).DisplayName);
    }
}
