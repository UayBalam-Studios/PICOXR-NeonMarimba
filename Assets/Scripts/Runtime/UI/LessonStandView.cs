using System;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>What the lesson stand shows (UI-14).</summary>
    public enum StandMode
    {
        Hidden,

        /// <summary>A lesson's phrase: note chips, progress, Hear again, Restart, End lesson.</summary>
        Lesson,

        /// <summary>The how-to card: three steps, Not now, Start.</summary>
        Intro,

        /// <summary>The learnt card: Play again, Listen, Done.</summary>
        Learnt,

        /// <summary>A tour step (GM-33): step dots, the step's strip, Skip step, End tour.</summary>
        Warmup,

        /// <summary>The tour's end card: Play freely, Learn a song.</summary>
        WarmupDone,

        /// <summary>The tour's welcome card (the first run): Skip tour, Start tour.</summary>
        TourWelcome,
    }

    /// <summary>The warm-up step's strip (GM-33, UI-14).</summary>
    public enum WarmupStrip
    {
        None,
        Chips,
        Meter,
        Roll,
        Slide,
        Loop,
    }

    /// <summary>How a note chip looks: played (faded), the next one (outlined in Low), the rest.</summary>
    public enum ChipState
    {
        Rest,
        Played,
        Next,
    }

    /// <summary>
    /// The lesson stand (UI-14, mockup "Lesson" and "Warm-up"): a 600 × 300-unit display at UI-01's 1.25 mm, a child of the
    /// InstrumentAnchor over the marimba's far side like a music stand — centred on the player, LessonStandBeyond past the
    /// bars' far edge, LessonStandHeight above the naturals' top, tilted back LessonStandTilt — poked with a mallet tip or
    /// pointed at. The RESONADOR's face; an eyebrow, a title and a status line; then, by <see cref="StandMode"/>, the
    /// lesson's note chips and progress, the how-to card, the learnt card, the tour's welcome card, a tour step's strip, or
    /// the tour's end card. A thin view: the LessonService and the WarmupService fill it and take its buttons' events. Text is set with
    /// TMP's SetText, so updates allocate nothing.
    /// </summary>
    public sealed class LessonStandView : MonoBehaviour
    {
        public const int ChipCount = 12;
        public const int StepCount = 12;
        public const int RollDotCount = 6;

        [SerializeField] UIConfig _config;
        [SerializeField] UITheme _theme;
        [Tooltip("For the stand's pose over the bars' far edge; wired in Bootstrap.")]
        [SerializeField, OptionalReference] InstrumentView _instrument;
        [SerializeField] Canvas _canvas;
        [SerializeField] TrackedDeviceGraphicRaycaster _raycaster;
        [SerializeField] CanvasGroup _group;

        [Localized] const string RollFormat = "{0:0} of {1:0}";

        [Header("Header")]
        [SerializeField, RuntimeText] TMP_Text _eyebrow;
        [SerializeField, RuntimeText] TMP_Text _title;
        [Tooltip("One line: the tour's longest (its welcome and end lines) shrink to fit the stand in every language.")]
        [SerializeField, RuntimeText(FitInEnglish = true, MinFitScale = 0.65f)] TMP_Text _status;
        [SerializeField] GameObject _steps;
        [SerializeField] Image[] _stepDots = Array.Empty<Image>();

        [Header("Note chips")]
        [SerializeField] GameObject _chips;
        [SerializeField] CanvasGroup[] _chipGroups = Array.Empty<CanvasGroup>();
        [SerializeField] Image[] _chipFills = Array.Empty<Image>();
        [SerializeField] Image[] _chipLines = Array.Empty<Image>();
        [SerializeField, RuntimeText] TMP_Text[] _chipNames = Array.Empty<TMP_Text>();
        [SerializeField] Image[] _chipUnderlines = Array.Empty<Image>();

        [Header("Lesson")]
        [SerializeField] GameObject _lesson;
        [SerializeField] Image _progress;
        [SerializeField] UiButton _hearAgain;
        [SerializeField] UiButton _restart;
        [SerializeField] UiButton _endLesson;

        [Header("How-to card")]
        [SerializeField] GameObject _intro;
        [SerializeField] UiButton _notNow;
        [SerializeField] UiButton _start;

        [Header("Learnt card")]
        [SerializeField] GameObject _learnt;
        [SerializeField] UiButton _playAgain;
        [SerializeField] UiButton _listen;
        [SerializeField] UiButton _done;

        [Header("Warm-up")]
        [SerializeField] GameObject _warmup;
        [SerializeField] UiButton _skipStep;
        [SerializeField] UiButton _endWarmup;
        [SerializeField] GameObject _meter;
        [SerializeField] RectTransform _meterSoftZone;
        [SerializeField] RectTransform _meterLoudZone;
        [SerializeField] RectTransform _meterSoftMark;
        [SerializeField] RectTransform _meterLoudMark;
        [SerializeField] RectTransform _meterTick;
        [SerializeField] Image _meterTickImage;
        [SerializeField] TMP_Text _softCheck;
        [SerializeField] TMP_Text _loudCheck;
        [SerializeField] GameObject _roll;
        [SerializeField] Image[] _rollDots = Array.Empty<Image>();
        [SerializeField] TMP_Text[] _rollLetters = Array.Empty<TMP_Text>();
        [SerializeField, RuntimeText] TMP_Text _rollCount;
        [SerializeField] GameObject _slide;
        [SerializeField] Image[] _slideLines = Array.Empty<Image>();
        [SerializeField] TMP_Text[] _slideTexts = Array.Empty<TMP_Text>();
        [SerializeField] GameObject _loop;
        [SerializeField, RuntimeText] TMP_Text _loopStatus;
        [SerializeField] Image _loopProgress;

        [Header("Warm-up end card")]
        [SerializeField] GameObject _warmupDone;
        [SerializeField] UiButton _playFreely;
        [SerializeField] UiButton _learnSong;

        [Header("Tour welcome card")]
        [SerializeField, OptionalReference] GameObject _welcome;
        [SerializeField, OptionalReference] UiButton _skipTour;
        [SerializeField, OptionalReference] UiButton _startTour;

        InstrumentAnchor _anchor;
        StandMode _mode = (StandMode)(-1);
        WarmupStrip _strip = (WarmupStrip)(-1);
        float _meterLeft;
        float _meterWidth;

        public event Action HearAgainPressed;
        public event Action RestartPressed;
        public event Action EndLessonPressed;
        public event Action NotNowPressed;
        public event Action StartPressed;
        public event Action PlayAgainPressed;
        public event Action ListenPressed;
        public event Action DonePressed;
        public event Action SkipStepPressed;
        public event Action EndWarmupPressed;
        public event Action PlayFreelyPressed;
        public event Action LearnSongPressed;
        public event Action SkipTourPressed;
        public event Action StartTourPressed;

        LocalizationService _localization;

        public StandMode Mode => _mode;

        public bool IsVisible => _mode != StandMode.Hidden;

        void Awake()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _canvas.worldCamera = origin.Camera;
            _hearAgain.onClick.AddListener(() => HearAgainPressed?.Invoke());
            _restart.onClick.AddListener(() => RestartPressed?.Invoke());
            _endLesson.onClick.AddListener(() => EndLessonPressed?.Invoke());
            _notNow.onClick.AddListener(() => NotNowPressed?.Invoke());
            _start.onClick.AddListener(() => StartPressed?.Invoke());
            _playAgain.onClick.AddListener(() => PlayAgainPressed?.Invoke());
            _listen.onClick.AddListener(() => ListenPressed?.Invoke());
            _done.onClick.AddListener(() => DonePressed?.Invoke());
            _skipStep.onClick.AddListener(() => SkipStepPressed?.Invoke());
            _endWarmup.onClick.AddListener(() => EndWarmupPressed?.Invoke());
            _playFreely.onClick.AddListener(() => PlayFreelyPressed?.Invoke());
            _learnSong.onClick.AddListener(() => LearnSongPressed?.Invoke());
            if (_skipTour != null) _skipTour.onClick.AddListener(() => SkipTourPressed?.Invoke());
            if (_startTour != null) _startTour.onClick.AddListener(() => StartTourPressed?.Invoke());
            RectTransform track = (RectTransform)_meterTick.parent;
            _meterLeft = 0f;
            _meterWidth = track.rect.width;
            SetMode(StandMode.Hidden);
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out _anchor)) _anchor.Moved += ApplyPose;
            GameServices.Registry.TryGet(out _localization);
            if (_instrument != null) _instrument.RangeChanged += OnRangeChanged;
            ApplyPose();
        }

        void OnDestroy()
        {
            if (_anchor != null) _anchor.Moved -= ApplyPose;
            if (_instrument != null) _instrument.RangeChanged -= OnRangeChanged;
        }

        // ---------------------------------------------------------------- modes

        public void SetMode(StandMode mode)
        {
            if (_mode == mode) return;

            _mode = mode;
            bool visible = mode != StandMode.Hidden;
            _canvas.enabled = visible;
            _raycaster.enabled = visible;
            _group.interactable = visible;
            _group.blocksRaycasts = visible;
            SetActive(_lesson, mode == StandMode.Lesson);
            SetActive(_intro, mode == StandMode.Intro);
            SetActive(_learnt, mode == StandMode.Learnt);
            SetActive(_warmup, mode == StandMode.Warmup);
            SetActive(_warmupDone, mode == StandMode.WarmupDone);
            if (_welcome != null) SetActive(_welcome, mode == StandMode.TourWelcome);
            SetActive(_steps, mode == StandMode.Warmup || mode == StandMode.WarmupDone);
            bool chips = mode == StandMode.Lesson || (mode == StandMode.Warmup && _strip == WarmupStrip.Chips);
            SetActive(_chips, chips);
        }

        /// <summary>The warm-up step's strip (in Warmup mode).</summary>
        public void SetStrip(WarmupStrip strip)
        {
            if (_strip == strip) return;

            _strip = strip;
            SetActive(_meter, strip == WarmupStrip.Meter);
            SetActive(_roll, strip == WarmupStrip.Roll);
            SetActive(_slide, strip == WarmupStrip.Slide);
            SetActive(_loop, strip == WarmupStrip.Loop);
            SetActive(_chips, _mode == StandMode.Lesson || (_mode == StandMode.Warmup && strip == WarmupStrip.Chips));
        }

        // ---------------------------------------------------------------- header

        public void SetEyebrow(string text) => _eyebrow.SetText(text);

        /// <summary>"LESSON · PHRASE 2 OF 4" style: a TMP format with two whole numbers ("{0:0} of {1:0}").</summary>
        public void SetEyebrow(string format, int a, int b) => _eyebrow.SetText(format, a, b);

        public void SetTitle(string text) => _title.SetText(text);

        public void SetStatus(string text) => _status.SetText(text);

        /// <summary>The warm-up's six dots: done ones in Mid, <paramref name="current"/> (0-based) in Low, the rest outlined.</summary>
        public void SetSteps(int current)
        {
            for (int i = 0; i < _stepDots.Length; i++)
            {
                _stepDots[i].color = i < current ? _theme.Mid : i == current ? _theme.Low : UITheme.Fade(_theme.Presence, 0.35f);
            }
        }

        // ---------------------------------------------------------------- note chips

        /// <summary>Shows the first <paramref name="count"/> chips.</summary>
        public void ShowChips(int count)
        {
            for (int i = 0; i < _chipGroups.Length; i++) SetActive(_chipGroups[i].gameObject, i < count);
        }

        /// <summary>Chip <paramref name="index"/>: the note's name, its colour underlined, and its state.</summary>
        public void SetChip(int index, string name, Color noteColor, ChipState state)
        {
            if (index < 0 || index >= _chipGroups.Length) return;

            _chipNames[index].SetText(name);
            _chipUnderlines[index].color = noteColor;
            _chipGroups[index].alpha = state == ChipState.Played ? 0.35f : 1f;
            _chipLines[index].color = state == ChipState.Next ? _theme.Low : UITheme.Fade(_theme.Presence, 0.22f);
            _chipFills[index].color = state == ChipState.Next ? UITheme.Fade(_theme.Low, 0.16f) : UITheme.Fade(_theme.Presence, 0.05f);
        }

        public void SetProgress(float fraction) => _progress.fillAmount = Mathf.Clamp01(fraction);

        // ---------------------------------------------------------------- warm-up strips

        /// <summary>Step 3's meter marks: the strengths (0..1) where the Soft layer ends and the Hard layer starts.</summary>
        public void SetMeterMarks(float soft, float loud)
        {
            soft = Mathf.Clamp01(soft);
            loud = Mathf.Clamp01(loud);
            Place(_meterSoftMark, soft);
            Place(_meterLoudMark, loud);
            _meterSoftZone.sizeDelta = new Vector2(soft * _meterWidth, _meterSoftZone.sizeDelta.y);
            _meterLoudZone.anchoredPosition = new Vector2(_meterLeft + loud * _meterWidth, _meterLoudZone.anchoredPosition.y);
            _meterLoudZone.sizeDelta = new Vector2((1f - loud) * _meterWidth, _meterLoudZone.sizeDelta.y);
        }

        /// <summary>Step 3: the last strike's strength (0..1, hidden when negative) in its note colour, and the two checks.</summary>
        public void SetMeter(float strength, Color color, bool softDone, bool loudDone)
        {
            bool shown = strength >= 0f;
            if (_meterTick.gameObject.activeSelf != shown) _meterTick.gameObject.SetActive(shown);
            if (shown)
            {
                Place(_meterTick, strength);
                _meterTickImage.color = color;
            }

            _softCheck.color = softDone ? _theme.Mid : _theme.Dim;
            _loudCheck.color = loudDone ? _theme.Mid : _theme.Dim;
        }

        /// <summary>Step 4: <paramref name="target"/> of the roll's dots shown, <paramref name="count"/> of them filled.</summary>
        public void SetRoll(int count, int target)
        {
            for (int i = 0; i < _rollDots.Length; i++)
            {
                SetActive(_rollDots[i].gameObject, i < target);
                bool filled = i < count;
                _rollDots[i].color = filled ? _theme.Low : UITheme.Fade(_theme.Presence, 0.35f);
                _rollLetters[i].color = filled ? _theme.OnLow : _theme.Dim;
            }

            _rollCount.SetText(_localization.T(RollFormat), count, target);
        }

        /// <summary>Step 5: the two slides, each ticked in Mid once done.</summary>
        public void SetSlide(bool up, bool down)
        {
            _slideLines[0].color = up ? _theme.Mid : UITheme.Fade(_theme.Presence, 0.35f);
            _slideTexts[0].color = up ? _theme.Mid : _theme.Ink;
            _slideLines[1].color = down ? _theme.Mid : UITheme.Fade(_theme.Presence, 0.35f);
            _slideTexts[1].color = down ? _theme.Mid : _theme.Ink;
        }

        /// <summary>Step 6: the looper's state in words, and how much of the first loop has been heard.</summary>
        public void SetLoop(string status, float heard)
        {
            _loopStatus.SetText(status);
            _loopProgress.fillAmount = Mathf.Clamp01(heard);
        }

        // ---------------------------------------------------------------- pose

        void OnRangeChanged(InstrumentLayout layout) => ApplyPose();

        /// <summary>Over the bars' far edge, centred on the player (the anchor, not the sliding instrument), tilted back.</summary>
        void ApplyPose()
        {
            if (_instrument == null || _instrument.Layout == null) return;

            InstrumentLayout layout = _instrument.Layout;
            float far = 0f;
            for (int i = 0; i < layout.BarCount; i++) far = Mathf.Max(far, layout[i].BackZ);
            transform.SetLocalPositionAndRotation(new Vector3(0f, _config.LessonStandHeight, far + _config.LessonStandBeyond),
                Quaternion.Euler(_config.LessonStandTilt, 0f, 0f));
        }

        void Place(RectTransform rect, float fraction)
        {
            Vector2 position = rect.anchoredPosition;
            position.x = _meterLeft + fraction * _meterWidth - rect.sizeDelta.x * 0.5f;
            rect.anchoredPosition = position;
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
