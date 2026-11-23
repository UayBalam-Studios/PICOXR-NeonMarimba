using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Notices (UI-07): one head-locked pill at a time, NoticeDistance ahead and NoticeBelowEye below the eyes, fading in
    /// and out over its NoticeSeconds; the newest replaces the current one. The only head-locked UI besides the scene
    /// fade (XR-06). Shows height nudges and re-centers itself; others post through <see cref="Post"/>. Text is set
    /// with TMP's SetText formats in the UI language (UI-18), so posting allocates nothing.
    /// </summary>
    public sealed class NoticeView : MonoBehaviour
    {
        [Localized] static readonly string[] RangeTexts = { "Range: Compact", "Range: Standard", "Range: Concert" };
        [Localized] const string HeightFormat = "Height {0:2} m";
        [Localized] const string Recentered = "Instrument re-centered";
        [Localized] const string LoopRecording = "Loop: recording";
        [Localized] const string LoopMaxLayers = "Loop: 4 layers max";
        [Localized] const string LoopCleared = "Loop cleared";
        [Localized] const string Calibrated = "Calibrated";
        [Localized] const string SongsHint = "Learn a song · Pause › Songs";
        [Localized] const string WarmupDone = "Warm-up done";
        [Localized] const string NowPlayingFormat = "Now playing · {0}";
        [Localized] const string LearntFormat = "Learnt · {0}";

        [SerializeField] UIConfig _config;
        [SerializeField] Canvas _canvas;
        [SerializeField] CanvasGroup _group;
        [SerializeField, RuntimeText] TMP_Text _text;
        [Tooltip("The songs, for their notices (GM-31, GM-32); wired in Bootstrap.")]
        [SerializeField, OptionalReference] DemoConfig _demo;

        NoticeQueue _queue;
        int _shownVersion;
        Transform _camera;
        InstrumentAnchor _anchor;
        LocalizationService _localization;
        string[] _nowPlaying = System.Array.Empty<string>();
        string[] _learnt = System.Array.Empty<string>();

        void Awake()
        {
            _queue = new NoticeQueue(_config.NoticeSeconds, _config.NoticeFadeSeconds);
            _canvas.enabled = false;
            BuildSongTexts();
        }

        /// <summary>The songs' notices, built once per language, so posting one allocates nothing.</summary>
        void BuildSongTexts()
        {
            if (_demo == null) return;

            if (_nowPlaying.Length != _demo.Songs.Length)
            {
                _nowPlaying = new string[_demo.Songs.Length];
                _learnt = new string[_demo.Songs.Length];
            }

            string nowPlaying = _localization.T(NowPlayingFormat);
            string learnt = _localization.T(LearntFormat);
            for (int i = 0; i < _demo.Songs.Length; i++)
            {
                string title = _demo.Songs[i] != null ? _demo.Songs[i].Title : string.Empty;
                _nowPlaying[i] = string.Format(nowPlaying, title);
                _learnt[i] = string.Format(learnt, title);
            }
        }

        void OnLanguageChanged(GameLanguage language)
        {
            BuildSongTexts();
            _shownVersion = -1; // the shown notice again, in the new language
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<NoticeView>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out NoticeView current) && current == this)
            {
                GameServices.Registry.Unregister<NoticeView>();
            }
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _camera = origin.Camera.transform;
            if (GameServices.Registry.TryGet(out _anchor)) _anchor.Adjusted += OnAdjusted;
            if (GameServices.Registry.TryGet(out _localization))
            {
                _localization.Changed += OnLanguageChanged;
                BuildSongTexts();
            }
        }

        void OnDestroy()
        {
            if (_anchor != null) _anchor.Adjusted -= OnAdjusted;
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
        }

        /// <param name="seconds">How long it stays; NoticeSeconds when not positive.</param>
        public void Post(NoticeKind kind, float value = 0f, float seconds = 0f) => _queue.Post(kind, value, seconds);

        void LateUpdate()
        {
            _queue.Tick(Time.unscaledDeltaTime);
            if (!_queue.Visible || _camera == null)
            {
                if (_canvas.enabled) _canvas.enabled = false;
                return;
            }

            if (_shownVersion != _queue.Version)
            {
                _shownVersion = _queue.Version;
                SetText(_queue.Kind, _queue.Value);
            }

            _canvas.enabled = true;
            _group.alpha = _queue.Alpha;
            transform.SetPositionAndRotation(
                _camera.position + _camera.rotation * new Vector3(0f, -_config.NoticeBelowEye, _config.NoticeDistance),
                _camera.rotation);
        }

        void SetText(NoticeKind kind, float value)
        {
            switch (kind)
            {
                case NoticeKind.Height:
                    _text.SetText(_localization.T(HeightFormat), value);
                    break;
                case NoticeKind.Recentered:
                    _text.SetText(_localization.T(Recentered));
                    break;
                case NoticeKind.Range:
                    _text.SetText(_localization.T(RangeTexts[Mathf.Clamp(Mathf.RoundToInt(value), 0, RangeTexts.Length - 1)]));
                    break;
                case NoticeKind.LoopRecording:
                    _text.SetText(_localization.T(LoopRecording));
                    break;
                case NoticeKind.LoopMaxLayers:
                    _text.SetText(_localization.T(LoopMaxLayers));
                    break;
                case NoticeKind.LoopCleared:
                    _text.SetText(_localization.T(LoopCleared));
                    break;
                case NoticeKind.Calibrated:
                    _text.SetText(_localization.T(Calibrated));
                    break;
                case NoticeKind.NowPlaying:
                    _text.SetText(SongText(_nowPlaying, value));
                    break;
                case NoticeKind.Learnt:
                    _text.SetText(SongText(_learnt, value));
                    break;
                case NoticeKind.SongsHint:
                    _text.SetText(_localization.T(SongsHint));
                    break;
                case NoticeKind.WarmupDone:
                    _text.SetText(_localization.T(WarmupDone));
                    break;
            }
        }

        static string SongText(string[] texts, float value)
        {
            int index = Mathf.RoundToInt(value);
            return index >= 0 && index < texts.Length ? texts[index] : string.Empty;
        }

        void OnAdjusted(InstrumentAdjustment adjustment)
        {
            if (adjustment == InstrumentAdjustment.HeightNudge) Post(NoticeKind.Height, _anchor.PlayHeight);
            else if (adjustment == InstrumentAdjustment.Recenter) Post(NoticeKind.Recentered);
        }
    }
}
