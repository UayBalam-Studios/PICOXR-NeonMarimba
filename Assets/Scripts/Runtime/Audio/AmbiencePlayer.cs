using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// Scenario ambience (AUD-03, XR-09): two looping 2D sources, created in Awake, that crossfade (equal power) over
    /// AmbienceCrossfadeSeconds on a switch. Volume = AudioGain(Master) × AudioGain(Ambience) × the bed's level ×
    /// the pause duck. The beds stay dry (no reverb zone mix). No allocations per frame.
    /// </summary>
    public sealed class AmbiencePlayer : MonoBehaviour
    {
        const int SlotCount = 2;

        [SerializeField] AudioConfig _config;

        readonly AudioSource[] _sources = new AudioSource[SlotCount];
        readonly float[] _bedGain = new float[SlotCount];
        readonly float[] _fade = new float[SlotCount];
        readonly float[] _fadeFrom = new float[SlotCount];
        readonly float[] _fadeTo = new float[SlotCount];
        int _active = -1;
        float _crossfadeElapsed = -1f;
        float _duck = 1f;
        SessionState _session;
        SettingsModel _settings;

        /// <summary>Volume steps 0–10 (AUD-04; follow the saved settings).</summary>
        public int MasterStep { get; set; }
        public int AmbienceStep { get; set; }

        void Awake()
        {
            MasterStep = _config.DefaultMasterStep;
            AmbienceStep = _config.DefaultAmbienceStep;
            if (GameServices.Registry.TryGet(out _settings))
            {
                ApplySettings();
                _settings.Changed += OnSettingChanged;
            }

            for (int i = 0; i < SlotCount; i++)
            {
                var slot = new GameObject(i == 0 ? "AmbienceA" : "AmbienceB");
                slot.transform.SetParent(transform, false);
                AudioSource source = slot.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.reverbZoneMix = 0f;
                source.dopplerLevel = 0f;
                source.volume = 0f;
                _sources[i] = source;
            }
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _session);
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.MasterStep || field == SettingField.AmbienceStep) ApplySettings();
        }

        void ApplySettings()
        {
            MasterStep = _settings.MasterStep;
            AmbienceStep = _settings.AmbienceStep;
        }

        /// <summary>Crossfades to <paramref name="clip"/> at <paramref name="levelDb"/> (ScenarioDefinition.AmbienceDb).</summary>
        public void CrossfadeTo(AudioClip clip, float levelDb)
        {
            if (_active >= 0 && _sources[_active].clip == clip && clip != null)
            {
                _bedGain[_active] = AudioGain.DbToLinear(levelDb);
                return;
            }

            int next = _active < 0 ? 0 : 1 - _active;
            for (int i = 0; i < SlotCount; i++)
            {
                _fadeFrom[i] = _fade[i];
                _fadeTo[i] = i == next ? 1f : 0f;
            }

            AudioSource source = _sources[next];
            source.Stop();
            source.clip = clip;
            _bedGain[next] = AudioGain.DbToLinear(levelDb);
            _fade[next] = 0f;
            _fadeFrom[next] = 0f;
            if (clip != null) source.Play();

            _active = next;
            _crossfadeElapsed = 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_crossfadeElapsed >= 0f)
            {
                _crossfadeElapsed += dt;
                float t = Mathf.Clamp01(_crossfadeElapsed / Mathf.Max(0.0001f, _config.AmbienceCrossfadeSeconds));
                // Equal-power curves: the incoming bed rises with sin, the outgoing one falls with cos.
                float rise = Mathf.Sin(t * Mathf.PI * 0.5f);
                float fall = Mathf.Cos(t * Mathf.PI * 0.5f);
                for (int i = 0; i < SlotCount; i++)
                {
                    _fade[i] = _fadeTo[i] > _fadeFrom[i]
                        ? _fadeFrom[i] + (_fadeTo[i] - _fadeFrom[i]) * rise
                        : _fadeFrom[i] * fall;
                }

                if (t >= 1f)
                {
                    _crossfadeElapsed = -1f;
                    for (int i = 0; i < SlotCount; i++)
                    {
                        _fade[i] = _fadeTo[i];
                        if (_fade[i] <= 0f && _sources[i].isPlaying) _sources[i].Stop();
                    }
                }
            }

            bool paused = _session != null && _session.IsPaused;
            float duckTarget = paused ? AudioGain.DbToLinear(_config.PauseAmbienceDuckDb) : 1f;
            _duck = Mathf.MoveTowards(_duck, duckTarget, dt / Mathf.Max(0.0001f, _config.AmbienceDuckFadeSeconds));

            float categoryGain = AudioGain.StepGain(MasterStep) * AudioGain.StepGain(AmbienceStep) * _duck;
            for (int i = 0; i < SlotCount; i++) _sources[i].volume = categoryGain * _bedGain[i] * _fade[i];
        }
    }
}
