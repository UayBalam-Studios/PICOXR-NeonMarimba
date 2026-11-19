using System;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Songs (UI-13, GM-31 – GM-33, mockup "Songs"): replaces the pause menu at its pose, as Options does. One row per song
    /// in DemoConfig.Songs order — its number, title, line, chips for its level, meter and length (built by the setup from the
    /// song assets), a LEARNT tag once its lesson was played through, Listen and Learn — plus Warm-up (GM-33's replay) and
    /// Back (to the pause menu).
    /// </summary>
    public sealed class SongsPanelView : PanelView
    {
        [Tooltip("Per song, in DemoConfig.Songs order.")]
        [SerializeField] UiButton[] _listen = Array.Empty<UiButton>();
        [SerializeField] UiButton[] _learn = Array.Empty<UiButton>();
        [SerializeField] GameObject[] _learntTags = Array.Empty<GameObject>();
        [SerializeField] UiButton _warmup;
        [SerializeField] UiButton _back;

        PanelRouter _router;
        ProgressService _progress;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < _listen.Length; i++)
            {
                int song = i;
                _listen[i].onClick.AddListener(() => _router?.Listen(song));
            }

            for (int i = 0; i < _learn.Length; i++)
            {
                int song = i;
                _learn[i].onClick.AddListener(() => _router?.Learn(song));
            }

            _warmup.onClick.AddListener(() => _router?.ReplayWarmup());
            _back.onClick.AddListener(() => _router?.Back());
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _router);
            GameServices.Registry.TryGet(out _progress);
        }

        public int SongCount => _learn.Length;

        protected override void OnShown()
        {
            for (int i = 0; i < _learntTags.Length; i++)
            {
                bool learnt = _progress != null && _progress.IsLearnt(i);
                if (_learntTags[i].activeSelf != learnt) _learntTags[i].SetActive(learnt);
            }
        }
    }
}
