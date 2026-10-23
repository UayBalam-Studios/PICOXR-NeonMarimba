using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The pause menu (UI-05): "Paused"; Resume (primary); Worlds, Options, Adjust Instrument, Re-center Instrument,
    /// Quit (secondary); footer "Menu to resume". Worlds, Adjust and Re-center are disabled outside Play, and Worlds is
    /// hidden while only one world ships (PRD v2.0).
    /// </summary>
    public sealed class PauseMenuView : PanelView
    {
        [SerializeField] UiButton _resume;
        [SerializeField] UiButton _worlds;
        [SerializeField] UiButton _options;
        [SerializeField] UiButton _adjust;
        [SerializeField] UiButton _recenter;
        [SerializeField] UiButton _quit;

        PanelRouter _router;
        GameFlow _flow;

        protected override void Awake()
        {
            base.Awake();
            _resume.onClick.AddListener(OnResume);
            _worlds.onClick.AddListener(OnWorlds);
            _options.onClick.AddListener(OnOptions);
            _adjust.onClick.AddListener(OnAdjust);
            _recenter.onClick.AddListener(OnRecenter);
            _quit.onClick.AddListener(OnQuit);
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _router);
            GameServices.Registry.TryGet(out _flow);
            _worlds.gameObject.SetActive(_flow == null || _flow.OffersWorldSelect);
        }

        protected override void OnShown()
        {
            bool play = _flow == null || _flow.State == FlowState.Play;
            _worlds.interactable = play;
            _adjust.interactable = play;
            _recenter.interactable = play;
        }

        void OnResume() => _router?.Resume();

        void OnWorlds() => _router?.OpenWorlds();

        void OnOptions() => _router?.OpenOptions();

        void OnAdjust() => _router?.Adjust();

        void OnRecenter() => _router?.Recenter();

        void OnQuit() => _router?.Quit();
    }
}
