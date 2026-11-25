using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.XR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Runs strike (and slide, GM-05b: while that controller's grip is held) and dead-stroke detection each LateUpdate on
    /// both mallet heads in instrument space and publishes the results on <see cref="StrikeBus"/> (GM-05 – GM-08). Just
    /// before rendering it applies the visual
    /// clamp and places each contact ring under the head as drawn (GM-11, GM-11b). Skipped
    /// while paused (the rings hide); every mallet's previous sample resets when the anchor moves, the range changes,
    /// tracking changes or the game resumes.
    /// </summary>
    public sealed class InstrumentController : MonoBehaviour
    {
        const int MalletCount = 2;

        [SerializeField] StrikeConfig _config;
        [SerializeField] MarimbaVisualConfig _marimba;
        [SerializeField] InstrumentView _view;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] MalletRig _leftMallet;
        [SerializeField] MalletRig _rightMallet;
        [SerializeField] ContactRingView _leftRing;
        [SerializeField] ContactRingView _rightRing;

        [Tooltip("GM-05b: a mallet slides along the bars only while its controller's grip is held: the grip button (Play/GripLeft, GripRight)...")]
        [SerializeField] InputActionReference _gripLeft;
        [SerializeField] InputActionReference _gripRight;

        [Tooltip("...or the grip's travel past StrikeConfig.GripHoldValue (Play/GripLeftValue, GripRightValue).")]
        [SerializeField] InputActionReference _gripLeftValue;
        [SerializeField] InputActionReference _gripRightValue;

        StrikeDetector _strikes;
        DeadStrokeDetector _deadStrokes;
        MalletVisualSolver _visual;
        readonly MalletRig[] _mallets = new MalletRig[MalletCount];
        readonly ContactRingView[] _rings = new ContactRingView[MalletCount];
        readonly InputAction[] _grips = new InputAction[MalletCount];
        readonly InputAction[] _gripValues = new InputAction[MalletCount];
        readonly bool[] _wasTracked = new bool[MalletCount];
        readonly float[] _visualDegrees = new float[MalletCount];
        SessionState _session;
        StrikeBus _bus;
        SettingsModel _settings;
        bool _strikesEnabled = true;

        public MalletRig LeftMallet => _leftMallet;

        public MalletRig RightMallet => _rightMallet;

        /// <summary>Off in Safety and HeightSetup (PanelRouter): no strikes, no dead strokes, no visual clamp.</summary>
        public bool StrikesEnabled
        {
            get => _strikesEnabled;
            set
            {
                if (_strikesEnabled == value) return;

                _strikesEnabled = value;
                if (value)
                {
                    ResetSamples(); // the first frame back must not see a jump as a strike
                    return;
                }

                for (int i = 0; i < MalletCount; i++) ClearVisual(i);
            }
        }

        void Awake()
        {
            _strikes = new StrikeDetector(_config, MalletCount);
            _deadStrokes = new DeadStrokeDetector(_config, MalletCount);
            _visual = new MalletVisualSolver(_config);
            _mallets[0] = _leftMallet;
            _mallets[1] = _rightMallet;
            _rings[0] = _leftRing;
            _rings[1] = _rightRing;
            _grips[0] = _gripLeft != null ? _gripLeft.action : null;
            _grips[1] = _gripRight != null ? _gripRight.action : null;
            _gripValues[0] = _gripLeftValue != null ? _gripLeftValue.action : null;
            _gripValues[1] = _gripRightValue != null ? _gripRightValue.action : null;
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<InstrumentController>();
            GameServices.Registry.Register(this);
            Application.onBeforeRender += OnBeforeRenderVisuals;
            for (int i = 0; i < MalletCount; i++)
            {
                _grips[i]?.Enable(); // shared with DebugInputRouter: never disabled here
                _gripValues[i]?.Enable();
            }
        }

        void OnDisable()
        {
            Application.onBeforeRender -= OnBeforeRenderVisuals;
            if (GameServices.Registry.TryGet(out InstrumentController current) && current == this)
            {
                GameServices.Registry.Unregister<InstrumentController>();
            }
        }

        void Start()
        {
            _session = GameServices.Registry.Get<SessionState>();
            _bus = GameServices.Registry.Get<StrikeBus>();

            SetLayout(_view.Layout);
            _view.RangeChanged += SetLayout;
            _anchor.Moved += ResetSamples;
            _session.Changed += OnSessionChanged;
            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
        }

        void OnDestroy()
        {
            if (_view != null) _view.RangeChanged -= SetLayout;
            if (_anchor != null) _anchor.Moved -= ResetSamples;
            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void LateUpdate()
        {
            if (_session.IsPaused || !_strikesEnabled)
            {
                for (int i = 0; i < MalletCount; i++) ClearVisual(i); // a mallet bent when the game paused straightens
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float time = Time.unscaledTime;
            Transform instrument = transform;
            InstrumentLayout layout = _strikes.Layout;

            for (int i = 0; i < MalletCount; i++)
            {
                MalletRig mallet = _mallets[i];
                if (mallet.IsTracked != _wasTracked[i])
                {
                    // GM-04: tracking lost or regained resets that mallet's previous sample.
                    _wasTracked[i] = mallet.IsTracked;
                    _strikes.ResetMallet(i);
                    _deadStrokes.ResetMallet(i);
                }

                if (!mallet.IsTracked)
                {
                    _rings[i].Hide();
                    continue;
                }

                Vector3 head = instrument.InverseTransformPoint(mallet.HeadWorld);
                _strikes.SampleGrip(i, _grips[i] != null && _grips[i].IsPressed(), _gripValues[i] != null ? _gripValues[i].ReadValue<float>() : 0f);
                if (_strikes.Step(i, head, dt, time, out StrikeHit hit))
                {
                    BarSpec bar = layout[hit.BarIndex];
                    Vector3 worldPos = instrument.TransformPoint(bar.CenterLocal);
                    _bus.PublishStrike(new StrikeEvent(bar.Midi, bar.Index, hit.Velocity01, mallet.Hand, worldPos, time));
                }

                if (_deadStrokes.Step(i, head, dt, out int damped))
                {
                    _bus.PublishDamp(new DampEvent(layout[damped].Midi, damped, mallet.Hand));
                }
            }
        }

        /// <summary>
        /// The visual clamp and the contact rings, from the controllers' final poses (they update again just before
        /// rendering, after LateUpdate), after XRI's own before-render update: the ring sits under the head as it's drawn
        /// and keeps up with it. Detection stays in LateUpdate on the tracked head.
        /// </summary>
        [BeforeRenderOrder(XRInteractionUpdateOrder.k_BeforeRenderLineVisual)]
        void OnBeforeRenderVisuals()
        {
            if (_session == null || _session.IsPaused || !_strikesEnabled) return; // LateUpdate hides the rings then

            Transform instrument = transform;
            InstrumentLayout layout = _strikes.Layout;
            for (int i = 0; i < MalletCount; i++)
            {
                MalletRig mallet = _mallets[i];
                if (!mallet.IsTracked)
                {
                    _visualDegrees[i] = 0f;
                    continue;
                }

                Vector3 head = instrument.InverseTransformPoint(mallet.HeadWorld);
                Vector3 grip = instrument.InverseTransformPoint(mallet.GripWorld);
                Vector3 axis = MalletVisualSolver.LevelAxis(instrument.InverseTransformDirection(mallet.PitchAxisWorld), head - grip);
                float pitch = _visual.SolvePitch(grip, head, axis, _visualDegrees[i]);
                _visualDegrees[i] = pitch;
                mallet.SetVisualTurn(pitch, instrument.TransformDirection(axis));

                Vector3 drawn = MalletVisualSolver.DrawnHead(grip, head, axis, pitch);
                ContactRing ring = ContactRingModel.Solve(layout, drawn, _config.HeadRadius, _marimba.ContactRingDistance, _marimba.ContactRingLift);
                if (ring.Visible) _rings[i].Show(ring, PitchColorMap.NoteColor(layout[ring.BarIndex].Midi).linear);
                else _rings[i].Hide();
            }
        }

        /// <summary>The mallet drawn as tracked and its ring hidden (paused, or strikes off).</summary>
        void ClearVisual(int mallet)
        {
            _mallets[mallet].ClearVisualTurn();
            _visualDegrees[mallet] = 0f;
            _rings[mallet].Hide();
        }

        void SetLayout(InstrumentLayout layout)
        {
            _strikes.SetLayout(layout);
            _deadStrokes.SetLayout(layout);
            _visual.SetLayout(layout);
        }

        void ResetSamples()
        {
            _strikes.ResetAll();
            _deadStrokes.ResetAll();
        }

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (next == PauseReason.None) ResetSamples(); // XR-09: resume resets every mallet sample
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.MalletAngle) ResetSamples(); // the head jumps to its new place
        }
    }
}
