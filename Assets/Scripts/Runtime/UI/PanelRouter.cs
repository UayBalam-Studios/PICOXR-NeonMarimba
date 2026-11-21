using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>What sits over the current state's panel while paused.</summary>
    public enum PanelOverlay
    {
        None,
        Pause,
        Options,

        /// <summary>UI-13 (GM-32): replaces the pause menu at its pose, as Options does.</summary>
        Songs,
    }

    /// <summary>
    /// Which panel is up (UI-02 – UI-06, UI-12, UI-13, UI-15, UI-17): one primary panel per <see cref="GameFlow"/> state
    /// (Safety: the safety notice; HeightSetup: the height setup; Play: the world-select panel when open), and while paused
    /// the pause menu with its Controls panel over anything (Options or Songs replaces it at the same pose), with the tour
    /// card under it while the tour asks for it. In Safety and HeightSetup strikes are off and the instrument, the RESONADOR
    /// and the looper console are hidden (the height setup shows ghost bars instead). Panels wait until the head is tracked.
    /// The menus — the safety notice, the height setup and the pause group — open at eye level and follow the view
    /// (<see cref="PanelFollow"/>, UI-15); the pause group and the tour card are on the Menu layer, drawn over the world by
    /// the menu camera, which is on only while they show, and so are both controllers' rays then, always on
    /// (<see cref="UiRayLineGate.SetMenuRays"/>). The world-select panel is placed once along the instrument's
    /// forward. A launch that starts in Play pauses into the menu once its boot world has loaded
    /// (<see cref="GameFlow.MenuAtLaunch"/>, UI-05). Registered for the views' buttons and the tour.
    /// </summary>
    public sealed class PanelRouter : MonoBehaviour
    {
        const PauseReason Blocking = PauseReason.FocusLost | PauseReason.HmdRemoved;

        [SerializeField] UIConfig _config;
        [SerializeField] PlacementConfig _placement;
        [SerializeField] Transform _camera;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] InstrumentView _instrument;
        [SerializeField] InstrumentController _strikes;
        [SerializeField] SafetyPanelView _safety;
        [SerializeField] HeightSetupPanelView _heightSetup;
        [SerializeField] ScenarioSelectPanelView _select;
        [SerializeField] PauseMenuView _pause;
        [SerializeField] OptionsPanelView _options;
        [SerializeField] ResonadorPanelView _resonador;
        [SerializeField, OptionalReference] LooperConsoleView _looper;
        [SerializeField, OptionalReference] SongsPanelView _songs;
        [Tooltip("UI-17: under the pause group while the tour asks for it.")]
        [SerializeField, OptionalReference] TourCardView _tourCard;
        [Tooltip("UI-15: the overlay camera that draws the Menu layer over the world; on only while a menu on it shows.")]
        [SerializeField, OptionalReference] Camera _menuCamera;

        GameFlow _flow;
        SessionState _session;
        SaveService _save;
        ScenarioService _bootScenarios;
        UiRayLineGate _rays;
        PanelOverlay _overlay;
        PanelOverlay _nextPauseOverlay = PanelOverlay.Pause;
        Pose _overlayPose;
        bool _overlayPlaced;
        bool _overlayMoving;
        Pose _safetyPose;
        bool _safetyMoving;
        Pose _heightPose;
        bool _heightMoving;
        bool _selectOpen;
        bool _refreshPending;

        public PanelOverlay Overlay => _overlay;

        /// <summary>The pause menu, Options or Songs is showing.</summary>
        public bool OverlayShown => _pause.IsVisible || _options.IsVisible || (_songs != null && _songs.IsVisible);

        /// <summary>The world-select panel is open (UI-04).</summary>
        public bool SelectOpen => _selectOpen;

        void OnEnable()
        {
            GameServices.Registry.Unregister<PanelRouter>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out PanelRouter current) && current == this)
            {
                GameServices.Registry.Unregister<PanelRouter>();
            }
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _flow);
            GameServices.Registry.TryGet(out _session);
            GameServices.Registry.TryGet(out _save);
            GameServices.Registry.TryGet(out _rays);
            if (_flow == null || _session == null)
            {
                Log.Error("PanelRouter needs GameFlow and SessionState.");
                enabled = false;
                return;
            }

            _flow.StateChanged += OnFlowChanged;
            _session.Changed += OnSessionChanged;
            if (_session.IsPaused) _overlay = PanelOverlay.Pause;
            if (_flow.MenuAtLaunch) OpenMenuOnceBooted();
            Refresh();
        }

        void OnDestroy()
        {
            if (_flow != null) _flow.StateChanged -= OnFlowChanged;
            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_bootScenarios != null) _bootScenarios.ScenarioChanged -= OnBootScenarioLoaded;
        }

        /// <summary>UI-05: the menu at launch, once the boot world is loaded, so the menu names it.</summary>
        void OpenMenuOnceBooted()
        {
            if (GameServices.Registry.TryGet(out ScenarioService scenarios) && scenarios.Current == null)
            {
                _bootScenarios = scenarios;
                _bootScenarios.ScenarioChanged += OnBootScenarioLoaded;
                return;
            }

            _session.OpenUserMenu();
        }

        void OnBootScenarioLoaded(ScenarioDefinition definition)
        {
            _bootScenarios.ScenarioChanged -= OnBootScenarioLoaded;
            _bootScenarios = null;
            _session.OpenUserMenu();
        }

        void Update()
        {
            // Panels wait for a tracked head before their first placement.
            if (_refreshPending && HeadReady) Refresh();

            // UI-15: the shown menus follow the view.
            float dt = Time.unscaledDeltaTime;
            Vector3 head = _camera.position;
            float yaw = _camera.eulerAngles.y;
            if (_overlayPlaced && OverlayShown &&
                PanelFollow.Step(ref _overlayPose, ref _overlayMoving, head, yaw, FollowSettings.For(_config, _config.PauseDistance), dt))
            {
                ShowOverlayAt(_overlayPose);
            }

            if (_safety.IsVisible &&
                PanelFollow.Step(ref _safetyPose, ref _safetyMoving, head, yaw, FollowSettings.For(_config, _config.SafetyDistance), dt))
            {
                _safety.Show(_safetyPose);
            }

            if (_heightSetup.IsVisible &&
                PanelFollow.Step(ref _heightPose, ref _heightMoving, head, yaw, FollowSettings.For(_config, _config.HeightSetupDistance), dt))
            {
                _heightSetup.Show(_heightPose);
            }

            PlaceTourCard();
        }

        void ShowOverlayAt(Pose pose)
        {
            if (_pause.IsVisible) _pause.Show(pose);
            if (_options.IsVisible) _options.Show(pose);
            if (_songs != null && _songs.IsVisible) _songs.Show(pose);
        }

        /// <summary>UI-17: the tour card, centred TourCardGap under the shown menu's bottom edge, while the tour wants it.</summary>
        void PlaceTourCard()
        {
            if (_tourCard == null) return;

            bool shown = OverlayShown;
            if (!_tourCard.Wanted || !shown)
            {
                _tourCard.Hide();
                return;
            }

            float menuHeight = _options.IsVisible ? _config.OptionsSize.y : _songs != null && _songs.IsVisible ? _config.SongsSize.y : _config.PauseSize.y;
            float drop = (menuHeight * 0.5f + _config.TourCardGap + _config.TourCardSize.y * 0.5f) * _config.CanvasScale;
            _tourCard.Show(new Pose(_overlayPose.position + _overlayPose.rotation * Vector3.down * drop, _overlayPose.rotation));
        }

        // ---------------------------------------------------------------- view actions

        public void Resume() => _session.Resume();

        /// <summary>Pause › Songs (UI-13): the Songs panel, at the pause menu's pose.</summary>
        public void OpenSongs()
        {
            if (_songs == null) return;
            _overlay = PanelOverlay.Songs;
            Refresh();
        }

        /// <summary>
        /// The warm-up's Learn a song (GM-33): pauses straight into the Songs panel. While already paused it just opens it.
        /// </summary>
        public void PauseIntoSongs()
        {
            if (_songs == null) return;
            if (_session.IsPaused)
            {
                OpenSongs();
                return;
            }

            _nextPauseOverlay = PanelOverlay.Songs;
            _session.ToggleUserMenu();
        }

        /// <summary>Songs › Listen (GM-31): resumes, then the song plays the marimba hands-free.</summary>
        public void Listen(int song)
        {
            if (!_session.Resume()) return;
            if (GameServices.Registry.TryGet(out Demo.LessonService lessons)) lessons.End();
            if (GameServices.Registry.TryGet(out Demo.WarmupService warmup)) warmup.End();
            if (GameServices.Registry.TryGet(out Demo.DemoService demo)) demo.Play(song);
        }

        /// <summary>Songs › Learn (GM-32): resumes into the song's lesson.</summary>
        public void Learn(int song)
        {
            if (!_session.Resume()) return;
            if (GameServices.Registry.TryGet(out Demo.DemoService demo)) demo.Stop();
            if (GameServices.Registry.TryGet(out Demo.WarmupService warmup)) warmup.End();
            if (GameServices.Registry.TryGet(out Demo.LessonService lessons)) lessons.Begin(song);
        }

        /// <summary>Songs › Warm-up (GM-33): resumes into the warm-up again.</summary>
        public void ReplayWarmup()
        {
            if (!_session.Resume()) return;
            if (GameServices.Registry.TryGet(out Demo.DemoService demo)) demo.Stop();
            if (GameServices.Registry.TryGet(out Demo.LessonService lessons)) lessons.End();
            if (GameServices.Registry.TryGet(out Demo.WarmupService warmup)) warmup.Begin();
        }

        /// <summary>Pause → Worlds: resumes (the instrument stays playable) and opens the world-select panel.</summary>
        public void OpenWorlds()
        {
            _selectOpen = true;
            if (!_session.Resume()) Refresh();
        }

        public void CloseSelect()
        {
            _selectOpen = false;
            Refresh();
        }

        public void OpenOptions()
        {
            _overlay = PanelOverlay.Options;
            Refresh();
        }

        /// <summary>Options → Done, Songs → Back: the pause menu again, at the same pose.</summary>
        public void Back()
        {
            _overlay = PanelOverlay.Pause;
            Refresh();
        }

        /// <summary>Pause → Adjust instrument, or Options → Redo height setup: resumes into the height setup.</summary>
        public void Adjust()
        {
            _session.Resume();
            _flow.BeginAdjust();
        }

        public void Quit()
        {
            _save?.Flush();
            Application.Quit();
        }

        // ---------------------------------------------------------------- events

        void OnFlowChanged(FlowState previous, FlowState next) => Refresh();

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (next == PauseReason.None)
            {
                _overlay = PanelOverlay.None;
            }
            else if (previous == PauseReason.None)
            {
                _overlay = _nextPauseOverlay;
                _overlayPlaced = false;
            }
            else if ((previous & Blocking) != 0 && (next & Blocking) == 0)
            {
                // Back from the system menu or the headset being put on again: bring the menu back in front of the head.
                _overlayPlaced = false;
                _pause.Hide();
                _options.Hide();
                if (_songs != null) _songs.Hide();
            }

            _nextPauseOverlay = PanelOverlay.Pause;

            Refresh();
        }

        // ---------------------------------------------------------------- layout

        bool HeadReady => _camera.localPosition.y > _placement.FirstHeightMinCameraY;

        void Refresh()
        {
            _refreshPending = false;
            FlowState state = _flow.State;
            bool paused = _session.IsPaused;

            _strikes.StrikesEnabled = state == FlowState.Play;
            _instrument.SetHidden(state != FlowState.Play);
            if (_resonador != null) _resonador.SetVisible(state == FlowState.Play);
            if (_looper != null) _looper.SetVisible(state == FlowState.Play);

            SetOverlay(_pause, paused && _overlay == PanelOverlay.Pause);
            SetOverlay(_options, paused && _overlay == PanelOverlay.Options);
            if (_songs != null) SetOverlay(_songs, paused && _overlay == PanelOverlay.Songs);
            SetPanel(_safety, !paused && state == FlowState.Safety);
            SetPanel(_heightSetup, !paused && state == FlowState.HeightSetup);
            SetPanel(_select, !paused && state == FlowState.Play && _selectOpen);

            // UI-15: the menu camera draws the Menu layer only while a menu on it shows, and the rays show over it then.
            bool overlay = OverlayShown;
            if (_menuCamera != null) _menuCamera.enabled = overlay;
            if (_rays != null) _rays.SetMenuRays(overlay && _menuCamera != null, _pause.gameObject.layer, _config.MenuRayLength);
            PlaceTourCard();
        }

        void SetPanel(PanelView view, bool visible)
        {
            if (!visible)
            {
                view.Hide();
                return;
            }

            if (view.IsVisible) return;

            if (!HeadReady)
            {
                _refreshPending = true;
                return;
            }

            view.Show(PoseFor(view));
        }

        /// <summary>The pause menu (with Controls), Options and Songs share one pose, placed when the pause opens and following the view.</summary>
        void SetOverlay(PanelView view, bool visible)
        {
            if (!visible)
            {
                view.Hide();
                return;
            }

            if (!_overlayPlaced)
            {
                if (!HeadReady)
                {
                    _refreshPending = true;
                    return;
                }

                _overlayPose = PoseFor(_pause);
                _overlayPlaced = true;
            }

            view.Show(_overlayPose);
        }

        /// <summary>A panel's pose as it opens; the menus start still at eye level (UI-15).</summary>
        Pose PoseFor(PanelView view)
        {
            Vector3 head = _camera.position;
            float yaw = _camera.eulerAngles.y;
            if (view == _safety)
            {
                _safetyMoving = false;
                return _safetyPose = PanelFollow.Place(head, yaw, FollowSettings.For(_config, _config.SafetyDistance));
            }

            if (view == _heightSetup)
            {
                _heightMoving = false;
                return _heightPose = PanelFollow.Place(head, yaw, FollowSettings.For(_config, _config.HeightSetupDistance));
            }

            if (view == _select) return PanelPlacement.AlongForward(head, _anchor.transform.forward, _config.SelectDistance, _config.SelectHeight);
            _overlayMoving = false;
            return PanelFollow.Place(head, yaw, FollowSettings.For(_config, _config.PauseDistance));
        }
    }
}
