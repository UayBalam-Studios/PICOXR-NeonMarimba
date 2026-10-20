using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Runs strike and dead-stroke detection each LateUpdate on both mallet heads in instrument space and publishes
    /// the results on <see cref="StrikeBus"/> (GM-05 – GM-08). Skipped while paused; every mallet's previous sample
    /// resets when the anchor moves, the range changes, tracking changes or the game resumes.
    /// </summary>
    public sealed class InstrumentController : MonoBehaviour
    {
        const int MalletCount = 2;

        [SerializeField] StrikeConfig _config;
        [SerializeField] InstrumentView _view;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] MalletRig _leftMallet;
        [SerializeField] MalletRig _rightMallet;

        StrikeDetector _strikes;
        DeadStrokeDetector _deadStrokes;
        MalletVisualSolver _visual;
        readonly MalletRig[] _mallets = new MalletRig[MalletCount];
        readonly bool[] _wasTracked = new bool[MalletCount];
        SessionState _session;
        StrikeBus _bus;

        void Awake()
        {
            _strikes = new StrikeDetector(_config, MalletCount);
            _deadStrokes = new DeadStrokeDetector(_config, MalletCount);
            _visual = new MalletVisualSolver(_config);
            _mallets[0] = _leftMallet;
            _mallets[1] = _rightMallet;
        }

        void Start()
        {
            _session = GameServices.Registry.Get<SessionState>();
            _bus = GameServices.Registry.Get<StrikeBus>();

            SetLayout(_view.Layout);
            _view.RangeChanged += SetLayout;
            _anchor.Moved += ResetSamples;
            _session.Changed += OnSessionChanged;
        }

        void OnDestroy()
        {
            if (_view != null) _view.RangeChanged -= SetLayout;
            if (_anchor != null) _anchor.Moved -= ResetSamples;
            if (_session != null) _session.Changed -= OnSessionChanged;
        }

        void LateUpdate()
        {
            if (_session.IsPaused) return;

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

                if (!mallet.IsTracked) continue;

                Vector3 head = instrument.InverseTransformPoint(mallet.HeadWorld);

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

                Vector3 grip = instrument.InverseTransformPoint(mallet.GripWorld);
                Vector3 axis = instrument.InverseTransformDirection(mallet.PitchAxisWorld);
                mallet.SetVisualPitch(_visual.SolvePitch(grip, head, axis));
            }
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
    }
}
