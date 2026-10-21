using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Every haptic in the game goes through here (XR-11), via each controller's XRI HapticImpulsePlayer. Live strikes
    /// buzz the striking hand in proportion to velocity; dead strokes buzz that hand; slides, re-centers and height
    /// nudges buzz the left hand. Repeats are scheduled without allocating.
    /// </summary>
    public sealed class HapticsService : MonoBehaviour
    {
        const int MaxPending = 8;

        struct PendingImpulse
        {
            public HapticImpulsePlayer Player;
            public float Amplitude;
            public float Duration;
            public float Gap;
            public int Remaining;
            public float NextTime;
        }

        [SerializeField] FeedbackConfig _config;
        [SerializeField] HapticImpulsePlayer _left;
        [SerializeField] HapticImpulsePlayer _right;

        readonly PendingImpulse[] _pending = new PendingImpulse[MaxPending];
        StrikeBus _bus;
        InstrumentAnchor _anchor;
        ReactiveGlobals _reactive;
        SettingsModel _settings;

        /// <summary>Haptics on or off (Options; follows the saved setting).</summary>
        public bool HapticsEnabled { get; set; }

        void Awake()
        {
            HapticsEnabled = _config.HapticsEnabledDefault;
            if (!GameServices.Registry.TryGet(out _settings)) return;

            HapticsEnabled = _settings.HapticsEnabled;
            _settings.Changed += OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.HapticsEnabled) HapticsEnabled = _settings.HapticsEnabled;
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<HapticsService>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out HapticsService current) && current == this)
            {
                GameServices.Registry.Unregister<HapticsService>();
            }
        }

        void Start()
        {
            _bus = GameServices.Registry.Get<StrikeBus>();
            _bus.Struck += OnStruck;
            _bus.Damped += OnDamped;
            if (GameServices.Registry.TryGet(out _anchor)) _anchor.Adjusted += OnAdjusted;
            if (GameServices.Registry.TryGet(out _reactive)) _reactive.Surge.SurgeStarted += OnSurgeStarted;
        }

        void OnDestroy()
        {
            if (_bus != null)
            {
                _bus.Struck -= OnStruck;
                _bus.Damped -= OnDamped;
            }

            if (_anchor != null) _anchor.Adjusted -= OnAdjusted;
            if (_reactive != null) _reactive.Surge.SurgeStarted -= OnSurgeStarted;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < MaxPending; i++)
            {
                if (_pending[i].Remaining <= 0 || now < _pending[i].NextTime) continue;

                _pending[i].Player.SendHapticImpulse(_pending[i].Amplitude, _pending[i].Duration);
                _pending[i].Remaining--;
                _pending[i].NextTime = now + _pending[i].Duration + _pending[i].Gap;
            }
        }

        public void Play(in HapticPattern pattern, Hand hand, float velocity01 = 1f)
        {
            if (!HapticsEnabled) return;

            HapticImpulsePlayer player = hand == Hand.Left ? _left : _right;
            if (player == null) return;

            float amplitude = pattern.Amplitude(velocity01);
            float duration = pattern.DurationFor(velocity01);
            player.SendHapticImpulse(amplitude, duration);
            if (pattern.Repeats > 1) Schedule(player, amplitude, duration, pattern.Gap, pattern.Repeats - 1);
        }

        public void PlayBoth(in HapticPattern pattern, float velocity01 = 1f)
        {
            Play(pattern, Hand.Left, velocity01);
            Play(pattern, Hand.Right, velocity01);
        }

        /// <summary>Which controller <paramref name="child"/> belongs to (an interactor or a mallet), if either.</summary>
        public bool TryGetHand(Transform child, out Hand hand)
        {
            hand = Hand.Right;
            if (child == null) return false;

            if (_left != null && child.IsChildOf(_left.transform))
            {
                hand = Hand.Left;
                return true;
            }

            return _right != null && child.IsChildOf(_right.transform);
        }

        void Schedule(HapticImpulsePlayer player, float amplitude, float duration, float gap, int repeats)
        {
            for (int i = 0; i < MaxPending; i++)
            {
                if (_pending[i].Remaining > 0) continue;

                _pending[i] = new PendingImpulse
                {
                    Player = player,
                    Amplitude = amplitude,
                    Duration = duration,
                    Gap = gap,
                    Remaining = repeats,
                    NextTime = Time.unscaledTime + duration + gap,
                };
                return;
            }
        }

        void OnStruck(StrikeEvent strike)
        {
            if (!strike.FromLoop) Play(_config.Strike, strike.Hand, strike.Velocity01);
        }

        void OnDamped(DampEvent damp) => Play(_config.DeadStroke, damp.Hand);

        void OnSurgeStarted() => PlayBoth(_config.SurgeStart);

        void OnAdjusted(InstrumentAdjustment adjustment)
        {
            if (adjustment == InstrumentAdjustment.HeightNudge) Play(_config.HeightNudge, Hand.Left);
            else Play(_config.InstrumentSlide, Hand.Left); // slides and re-centers (5.4)
        }
    }
}
