using TMPro;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The pause menu (UI-05, mockup "Pause menu"): the world eyebrow (the current world's), "PAUSED", Resume (primary, MENU hint), Choose world
    /// (the current world as its hint; it opens UI-04), Adjust instrument ("Redo height setup"), Options ("Practice,
    /// sound, comfort"), Songs ("Listen or learn · 4 songs", GM-32: it opens UI-13) and Quit, with the Controls panel beside
    /// it on the same canvas. Choose world, Adjust and Songs are disabled outside Play.
    /// </summary>
    public sealed class PauseMenuView : PanelView
    {
        [SerializeField, RuntimeText] TMP_Text _eyebrow;
        [SerializeField] UiButton _resume;
        [SerializeField] UiButton _worlds;
        [SerializeField, RuntimeText] TMP_Text _worldsHint;
        [SerializeField] UiButton _adjust;
        [SerializeField] UiButton _options;
        [SerializeField] UiButton _songs;
        [SerializeField] UiButton _quit;

        PanelRouter _router;
        GameFlow _flow;
        ScenarioService _scenarios;
        LocalizationService _localization;

        protected override void Awake()
        {
            base.Awake();
            _resume.onClick.AddListener(OnResume);
            _worlds.onClick.AddListener(OnWorlds);
            _adjust.onClick.AddListener(OnAdjust);
            _options.onClick.AddListener(OnOptions);
            _songs.onClick.AddListener(OnSongs);
            _quit.onClick.AddListener(OnQuit);
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _router);
            GameServices.Registry.TryGet(out _flow);
            GameServices.Registry.TryGet(out _scenarios);
            if (GameServices.Registry.TryGet(out _localization)) _localization.Changed += OnLanguageChanged;
        }

        void OnDestroy()
        {
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
        }

        void OnLanguageChanged(GameLanguage language)
        {
            if (IsVisible) ShowWorld();
        }

        protected override void OnShown()
        {
            bool play = _flow == null || _flow.State == FlowState.Play;
            _worlds.interactable = play;
            _adjust.interactable = play;
            _songs.interactable = play;
            ShowWorld();
        }

        /// <summary>The current world's name and its eyebrow, in the UI language (UI-18; the names stay as they are).</summary>
        void ShowWorld()
        {
            ScenarioDefinition current = _scenarios != null ? _scenarios.Current : null;
            if (current == null) return;

            _worldsHint.SetText(current.DisplayName);
            if (_eyebrow != null && !string.IsNullOrEmpty(current.Eyebrow)) _eyebrow.SetText(_localization.T(current.Eyebrow));
        }

        void OnResume() => _router?.Resume();

        void OnWorlds() => _router?.OpenWorlds();

        void OnAdjust() => _router?.Adjust();

        void OnOptions() => _router?.OpenOptions();

        void OnSongs() => _router?.OpenSongs();

        void OnQuit() => _router?.Quit();
    }
}
