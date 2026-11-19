using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>The warm-up's steps (GM-33), in order; <see cref="Done"/> is the end card.</summary>
    public enum WarmupStep
    {
        Strike,
        Follow,
        SoftLoud,
        Roll,
        Slide,
        Loop,
        Done,
    }

    /// <summary>
    /// The first-run warm-up (GM-33), plain C# and allocation-free: six short steps — strike the glowing bar, follow the
    /// lights through a five-note tune, a soft strike and a loud one (by the sample layer they sound), a roll of
    /// alternating mallets, a slide each way (skipped where the marimba can't slide), and a loop played back once — then the
    /// end card. Every step waits; nothing is timed or scored. A done step says "Nice!" and the next follows after
    /// WarmupStepDoneSeconds. Skip step and End come from the stand.
    /// </summary>
    public sealed class WarmupModel
    {
        public const int StepCount = 6;

        readonly DemoConfig _config;
        float _clock;
        float _niceTimer = -1f;
        float _lastRollTime;
        Hand _lastRollHand;
        float _loopHeard;
        bool _canSlide = true;

        public WarmupModel(DemoConfig config)
        {
            _config = config;
        }

        public bool IsActive { get; private set; }

        public WarmupStep Step { get; private set; }

        /// <summary>1–6 for the steps; 6 on the end card too.</summary>
        public int StepNumber => Step == WarmupStep.Done ? StepCount : (int)Step + 1;

        /// <summary>"Nice!": the step is done and the next one is coming.</summary>
        public bool Celebrating => _niceTimer >= 0f;

        /// <summary>Step 2: notes of the tune played.</summary>
        public int TuneIndex { get; private set; }

        public int TuneLength => _config.WarmupTune.Length;

        /// <summary>Step 3: a soft strike, a loud strike, and the last strike's strength (0..1).</summary>
        public bool SoftDone { get; private set; }
        public bool LoudDone { get; private set; }
        public float LastStrength { get; private set; }

        /// <summary>Step 4: alternating strokes so far.</summary>
        public int RollCount { get; private set; }

        public int RollTarget => _config.WarmupRollStrikes;

        /// <summary>Step 5: a slide toward the high notes, and one back.</summary>
        public bool SlidUp { get; private set; }
        public bool SlidDown { get; private set; }

        /// <summary>Step 6: how much of the first loop has been heard (0..1).</summary>
        public float LoopHeard { get; private set; }

        /// <summary>The bar to strike now, as MIDI (−1 when the step has none, or while celebrating).</summary>
        public int CueMidi
        {
            get
            {
                if (!IsActive || Celebrating) return -1;
                switch (Step)
                {
                    case WarmupStep.Strike: return _config.WarmupStrikeMidi;
                    case WarmupStep.Follow: return TuneIndex < TuneLength ? _config.WarmupTune[TuneIndex] : -1;
                    case WarmupStep.SoftLoud: return _config.WarmupSoftLoudMidi;
                    case WarmupStep.Roll: return _config.WarmupRollMidi;
                    default: return -1;
                }
            }
        }

        /// <summary>Step 2's look-ahead: the tune's note <paramref name="k"/> after the next one (−1 past its end).</summary>
        public int AheadMidi(int k)
        {
            if (!IsActive || Celebrating || Step != WarmupStep.Follow) return -1;
            int index = TuneIndex + k;
            return index < TuneLength ? _config.WarmupTune[index] : -1;
        }

        /// <summary>Starts at step 1. <paramref name="canSlide"/>: whether the marimba can slide at its size and distance.</summary>
        public void Begin(bool canSlide)
        {
            IsActive = true;
            _canSlide = canSlide;
            _clock = 0f;
            Enter(WarmupStep.Strike);
        }

        /// <summary>Whether the marimba can slide now (the size or distance may change during the warm-up).</summary>
        public void SetCanSlide(bool canSlide)
        {
            _canSlide = canSlide;
            if (!canSlide && IsActive && Step == WarmupStep.Slide && !Celebrating) Enter(WarmupStep.Loop);
        }

        public void End()
        {
            IsActive = false;
            _niceTimer = -1f;
        }

        /// <summary>Skip step: on to the next step at once (from the last, the end card).</summary>
        public void Skip()
        {
            if (!IsActive || Step == WarmupStep.Done) return;
            Enter(Step + 1);
        }

        /// <summary>
        /// The player struck <paramref name="midi"/> with <paramref name="hand"/>; <paramref name="soft"/> and
        /// <paramref name="loud"/>: whether it sounded the Soft or the Hard sample layer; <paramref name="strength"/>: its
        /// velocity (0..1).
        /// </summary>
        public void OnStrike(int midi, Hand hand, bool soft, bool loud, float strength)
        {
            if (!IsActive || Celebrating) return;

            switch (Step)
            {
                case WarmupStep.Strike:
                    if (midi == _config.WarmupStrikeMidi) Complete();
                    break;
                case WarmupStep.Follow:
                    if (TuneIndex < TuneLength && midi == _config.WarmupTune[TuneIndex] && ++TuneIndex >= TuneLength) Complete();
                    break;
                case WarmupStep.SoftLoud:
                    if (midi != _config.WarmupSoftLoudMidi) break;
                    LastStrength = strength;
                    if (soft) SoftDone = true;
                    if (loud) LoudDone = true;
                    if (SoftDone && LoudDone) Complete();
                    break;
                case WarmupStep.Roll:
                    if (midi != _config.WarmupRollMidi)
                    {
                        RollCount = 0;
                        break;
                    }

                    bool continues = RollCount > 0 && hand != _lastRollHand && _clock - _lastRollTime <= _config.WarmupRollGap;
                    RollCount = continues ? RollCount + 1 : 1;
                    _lastRollHand = hand;
                    _lastRollTime = _clock;
                    if (RollCount >= _config.WarmupRollStrikes) Complete();
                    break;
            }
        }

        /// <summary>The marimba slid an octave: <paramref name="sign"/> +1 toward the high notes.</summary>
        public void OnSlide(int sign)
        {
            if (!IsActive || Celebrating || Step != WarmupStep.Slide) return;

            if (sign > 0) SlidUp = true;
            else if (sign < 0) SlidDown = true;
            if (SlidUp && SlidDown) Complete();
        }

        /// <summary>
        /// Step 6, every frame: the looper's state, layers and loop length (s). The step is done once a loop has played back
        /// for its whole length.
        /// </summary>
        public void TickLoop(LoopState state, int layers, double length, float dt)
        {
            if (!IsActive || Celebrating || Step != WarmupStep.Loop) return;

            bool playing = layers > 0 && length > 0.0 && (state == LoopState.Playing || state == LoopState.Overdubbing);
            if (!playing)
            {
                if (layers == 0) _loopHeard = 0f;
                LoopHeard = layers == 0 ? 0f : LoopHeard;
                return;
            }

            _loopHeard += dt;
            LoopHeard = (float)System.Math.Min(1.0, _loopHeard / length);
            if (_loopHeard >= length) Complete();
        }

        public void Tick(float dt)
        {
            if (!IsActive) return;

            _clock += dt;
            if (Step == WarmupStep.Roll && RollCount > 0 && !Celebrating && _clock - _lastRollTime > _config.WarmupRollGap) RollCount = 0;
            if (!Celebrating) return;

            _niceTimer += dt;
            if (_niceTimer >= _config.WarmupStepDoneSeconds) Enter(Step + 1);
        }

        void Complete() => _niceTimer = 0f;

        void Enter(WarmupStep step)
        {
            if (step == WarmupStep.Slide && !_canSlide) step = WarmupStep.Loop;
            Step = step;
            _niceTimer = -1f;
            TuneIndex = 0;
            SoftDone = false;
            LoudDone = false;
            LastStrength = 0f;
            RollCount = 0;
            SlidUp = false;
            SlidDown = false;
            _loopHeard = 0f;
            LoopHeard = 0f;
        }
    }
}
