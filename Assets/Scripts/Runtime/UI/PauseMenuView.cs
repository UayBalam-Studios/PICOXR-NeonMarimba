using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The pause menu (UI-05, mockup "Pause menu"): the world eyebrow, "PAUSED", Resume (primary, MENU hint), Choose world,
    /// Adjust instrument ("Redo height setup"), Options ("Practice, sound, comfort") and Quit, with the Controls panel
    /// beside it on the same canvas. Choose world is hidden while only one world ships (PRD v2.0); it and Adjust are
    /// disabled outside Play.
    /// </summary>
    public sealed class PauseMenuView : PanelView
    {
        [SerializeField] UiButton _resume;
        [SerializeField] UiButton _worlds;
        [SerializeField] UiButton _adjust;
        [SerializeField] UiButton _options;
        [SerializeField] UiButton _quit;

        PanelRouter _router;
        GameFlow _flow;

        protected override void Awake()
        {
            base.Awake();
            _resume.onClick.AddListener(OnResume);
            _worlds.onClick.AddListener(OnWorlds);
            _adjust.onClick.AddListener(OnAdjust);
            _options.onClick.AddListener(OnOptions);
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
        }

        void OnResume() => _router?.Resume();

        void OnWorlds() => _router?.OpenWorlds();

        void OnAdjust() => _router?.Adjust();

        void OnOptions() => _router?.OpenOptions();

        void OnQuit() => _router?.Quit();
    }
}
