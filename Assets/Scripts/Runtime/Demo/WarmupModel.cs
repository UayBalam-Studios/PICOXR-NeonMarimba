using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>The tour's steps (GM-33), in order; <see cref="Done"/> is the end card.</summary>
    public enum WarmupStep
    {
        Strike,
        Follow,
        SoftLoud,
        Roll,
        Slide,
        Loop,

        /// <summary>A drum loop from the looper console's BEAT row (GM-34).</summary>
        Beat,

        /// <summary>The Menu button on the left controller opens the pause menu (UI-05, UI-16).</summary>
        Menu,

        /// <summary>Options › Practice › Note labels (GM-27).</summary>
        NoteNames,

        /// <summary>Options › Practice › Scale highlight (GM-28).</summary>
        Scale,

        /// <summary>Pause › Choose a world, then a world (UI-04).</summary>
        World,

        /// <summary>Pause › Songs (UI-13).</summary>
        Songs,

        Done,
    }

    /// <summary>
    /// The first-run tour (GM-33), plain C# and allocation-free: a welcome card (Start tour, Skip tour), then twelve hands-on
    /// steps — the playing basics at the marimba (strike the glowing bar, follow the lights through a five-note tune, a soft
    /// strike and a loud one, a roll of alternating mallets, a slide each way (skipped where the marimba can't slide), a loop
    /// played back once), then the app around it (pick a drum loop on the looper console, open the pause menu with the Menu
    /// button, turn on note names, turn on a scale highlight, change the world, open Songs) — and the end card. Every step
    /// waits for the player to do it; nothing is timed or scored. A done step says "Nice!" and the next follows after
    /// WarmupStepDoneSeconds. Skip step and End tour are always there.
    /// </summary>
    public sealed class WarmupModel
    {
        public const int StepCount = 12;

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

        /// <summary>The welcome card is up: the tour waits for Start tour (or Skip tour ends it).</summary>
        public bool AtWelcome { get; private set; }

        public WarmupStep Step { get; private set; }

        /// <summary>1–12 for the steps; 12 on the end card too.</summary>
        public int StepNumber => Step == WarmupStep.Done ? StepCount : (int)Step + 1;

        /// <summary>"Nice!": the step is done and the next one is coming.</summary>
        public bool Celebrating => _niceTimer >= 0f;

        /// <summary>A step the player does in the pause menu (the tour card says what to do there).</summary>
        public static bool IsMenuStep(WarmupStep step) => step == WarmupStep.NoteNames || step == WarmupStep.Scale || step == WarmupStep.Songs;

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

        /// <summary>The bar to strike now, as MIDI (−1 when the step has none, on the welcome card, or while celebrating).</summary>
        public int CueMidi
        {
            get
            {
                if (!IsActive || AtWelcome || Celebrating) return -1;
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
            if (!IsActive || AtWelcome || Celebrating || Step != WarmupStep.Follow) return -1;
            int index = TuneIndex + k;
            return index < TuneLength ? _config.WarmupTune[index] : -1;
        }

        /// <summary>
        /// Starts the tour: on the welcome card when <paramref name="welcome"/> (the first run), else at step 1 (Songs › Tour).
        /// <paramref name="canSlide"/>: whether the marimba can slide at its size and distance.
        /// </summary>
        public void Begin(bool canSlide, bool welcome = false)
        {
            IsActive = true;
            AtWelcome = welcome;
            _canSlide = canSlide;
            _clock = 0f;
            Enter(WarmupStep.Strike);
        }

        /// <summary>The welcome card's Start tour.</summary>
        public void StartTour()
        {
            if (!IsActive || !AtWelcome) return;

            AtWelcome = false;
            Enter(WarmupStep.Strike);
        }

        /// <summary>Whether the marimba can slide now (the size or distance may change during the tour).</summary>
        public void SetCanSlide(bool canSlide)
        {
            _canSlide = canSlide;
            if (!canSlide && Live && Step == WarmupStep.Slide) Enter(WarmupStep.Loop);
        }

        public void End()
        {
            IsActive = false;
            AtWelcome = false;
            _niceTimer = -1f;
        }

        /// <summary>Skip step: on to the next step at once (from the last, the end card).</summary>
        public void Skip()
        {
            if (!IsActive || AtWelcome || Step == WarmupStep.Done) return;
            Enter(Step + 1);
        }

        /// <summary>A step is waiting for the player (not the welcome card, not celebrating).</summary>
        bool Live => IsActive && !AtWelcome && !Celebrating;

        /// <summary>
        /// The player struck <paramref name="midi"/> with <paramref name="hand"/>, <paramref name="strength"/> its velocity
        /// (0..1). True when it counted — the step moved on or got closer — so the cue can pop.
        /// </summary>
        public bool OnStrike(int midi, Hand hand, float strength)
        {
            if (!Live) return false;

            switch (Step)
            {
                case WarmupStep.Strike:
                    if (midi != _config.WarmupStrikeMidi) return false;
                    Complete();
                    return true;
                case WarmupStep.Follow:
                    if (TuneIndex >= TuneLength || midi != _config.WarmupTune[TuneIndex]) return false;
                    if (++TuneIndex >= TuneLength) Complete();
                    return true;
                case WarmupStep.SoftLoud:
                    if (midi != _config.WarmupSoftLoudMidi) return false;
                    LastStrength = strength;
                    bool soft = !SoftDone && strength <= _config.WarmupSoftMax;
                    bool loud = !LoudDone && strength >= _config.WarmupLoudMin;
                    SoftDone |= soft;
                    LoudDone |= loud;
                    if (SoftDone && LoudDone) Complete();
                    return soft || loud;
                case WarmupStep.Roll:
                    if (midi != _config.WarmupRollMidi)
                    {
                        RollCount = 0;
                        return false;
                    }

                    bool continues = RollCount > 0 && hand != _lastRollHand && _clock - _lastRollTime <= _config.WarmupRollGap;
                    RollCount = continues ? RollCount + 1 : 1;
                    _lastRollHand = hand;
                    _lastRollTime = _clock;
                    if (RollCount >= _config.WarmupRollStrikes) Complete();
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The marimba slid an octave: <paramref name="sign"/> +1 toward the high notes.</summary>
        public void OnSlide(int sign)
        {
            if (!Live || Step != WarmupStep.Slide) return;

            if (sign > 0) SlidUp = true;
            else if (sign < 0) SlidDown = true;
            if (SlidUp && SlidDown) Complete();
        }

        /// <summary>Step 7: a drum loop (not the plain click) is playing.</summary>
        public void OnBeat(bool drumPlaying) => CompleteIf(WarmupStep.Beat, drumPlaying);

        /// <summary>Step 8: the Menu button opened the pause menu.</summary>
        public void OnMenuOpened() => CompleteIf(WarmupStep.Menu, true);

        /// <summary>Step 9: the note labels setting changed.</summary>
        public void OnNoteLabels() => CompleteIf(WarmupStep.NoteNames, true);

        /// <summary>Step 10: a scale setting changed; <paramref name="highlightOn"/>: scale highlighting is on.</summary>
        public void OnScale(bool highlightOn) => CompleteIf(WarmupStep.Scale, highlightOn);

        /// <summary>Step 11: a world was chosen (or the world-select panel closed).</summary>
        public void OnWorldChosen() => CompleteIf(WarmupStep.World, true);

        /// <summary>Step 12: the Songs panel opened.</summary>
        public void OnSongsOpened() => CompleteIf(WarmupStep.Songs, true);

        /// <summary>
        /// Step 6, every frame: the looper's state, layers and loop length (s). The step is done once a loop has played back
        /// for its whole length.
        /// </summary>
        public void TickLoop(LoopState state, int layers, double length, float dt)
        {
            if (!Live || Step != WarmupStep.Loop) return;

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

        void CompleteIf(WarmupStep step, bool condition)
        {
            if (condition && Live && Step == step) Complete();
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
