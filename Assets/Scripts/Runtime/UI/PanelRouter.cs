using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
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
    }

    /// <summary>
    /// Which panel is up (UI-02 – UI-06): one primary panel per <see cref="GameFlow"/> state (Safety: the safety notice;
    /// Calibrate: calibration; Play: the world-select panel when open), and while paused the pause menu over anything
    /// (Options replaces it at the same pose). In Safety and Calibrate strikes are off and the instrument is hidden
    /// (it reappears in Calibrate once a height is set). Panels are placed yaw-only in front of the head when shown,
    /// waiting until the head is tracked. Registered for the views' buttons.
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
        [SerializeField] CalibrationPanelView _calibration;
        [SerializeField] ScenarioSelectPanelView _select;
        [SerializeField] PauseMenuView _pause;
        [SerializeField] OptionsPanelView _options;

        GameFlow _flow;
        SessionState _session;
        SettingsModel _settings;
        SaveService _save;
        PanelOverlay _overlay;
        Pose _overlayPose;
        bool _overlayPlaced;
        bool _selectOpen;
        bool _heightSetInCalibration;
        bool _refreshPending;

        public PanelOverlay Overlay => _overlay;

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
            GameServices.Registry.TryGet(out _settings);
            GameServices.Registry.TryGet(out _save);
            if (_flow == null || _session == null)
            {
                Log.Error("PanelRouter needs GameFlow and SessionState.");
                enabled = false;
                return;
            }

            _flow.StateChanged += OnFlowChanged;
            _session.Changed += OnSessionChanged;
            if (_settings != null) _settings.Changed += OnSettingChanged;
            if (_session.IsPaused) _overlay = PanelOverlay.Pause;
            Refresh();
        }

        void OnDestroy()
        {
            if (_flow != null) _flow.StateChanged -= OnFlowChanged;
            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void Update()
        {
            // Panels wait for a tracked head before their first placement.
            if (_refreshPending && HeadReady) Refresh();
        }

        // ---------------------------------------------------------------- view actions

        public void Resume() => _session.Resume();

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

        /// <summary>Options → Back: the pause menu again, at the same pose.</summary>
        public void Back()
        {
            _overlay = PanelOverlay.Pause;
            Refresh();
        }

        /// <summary>Pause → Adjust Instrument: resumes into calibration.</summary>
        public void Adjust()
        {
            _session.Resume();
            _flow.BeginAdjust();
        }

        /// <summary>Pause → Re-center Instrument: stays paused; the notice confirms it.</summary>
        public void Recenter() => _anchor.Recenter();

        public void Quit()
        {
            _save?.Flush();
            Application.Quit();
        }

        // ---------------------------------------------------------------- events

        void OnFlowChanged(FlowState previous, FlowState next)
        {
            if (next == FlowState.Calibrate) _heightSetInCalibration = false;
            if (next == FlowState.Play && _flow.SelectPending)
            {
                _selectOpen = true;
                _flow.ConsumeSelect();
            }

            Refresh();
        }

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (next == PauseReason.None)
            {
                _overlay = PanelOverlay.None;
            }
            else if (previous == PauseReason.None)
            {
                _overlay = PanelOverlay.Pause;
                _overlayPlaced = false;
            }
            else if ((previous & Blocking) != 0 && (next & Blocking) == 0)
            {
                // Back from the system menu or the headset being put on again: bring the menu back in front of the head.
                _overlayPlaced = false;
                _pause.Hide();
                _options.Hide();
            }

            Refresh();
        }

        void OnSettingChanged(SettingField field)
        {
            if (field != SettingField.PlayHeight || _flow.State != FlowState.Calibrate || !_settings.HasPlayHeight) return;

            _heightSetInCalibration = true; // UI-03: the bars appear where the player put them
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
            _instrument.SetHidden(state == FlowState.Safety || (state == FlowState.Calibrate && !_heightSetInCalibration));

            SetOverlay(_pause, paused && _overlay == PanelOverlay.Pause);
            SetOverlay(_options, paused && _overlay == PanelOverlay.Options);
            SetPanel(_safety, !paused && state == FlowState.Safety);
            SetPanel(_calibration, !paused && state == FlowState.Calibrate);
            SetPanel(_select, !paused && state == FlowState.Play && _selectOpen);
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

        /// <summary>The pause menu and Options share one pose, chosen when the pause opens.</summary>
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

        Pose PoseFor(PanelView view)
        {
            Vector3 head = _camera.position;
            float yaw = _camera.eulerAngles.y;
            if (view == _safety) return PanelPlacement.AheadOfHead(head, yaw, _config.SafetyDistance, _config.SafetyHeight);
            if (view == _calibration) return PanelPlacement.AheadOfHead(head, yaw, _config.CalibrationDistance, _config.CalibrationHeight);
            if (view == _select) return PanelPlacement.AlongForward(head, _anchor.transform.forward, _config.SelectDistance, _config.SelectHeight);
            return PanelPlacement.AheadOfHead(head, yaw, _config.PauseDistance, -_config.PauseHeightBelowEye);
        }
    }
}
