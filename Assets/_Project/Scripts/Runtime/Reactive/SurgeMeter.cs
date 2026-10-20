using System;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    public enum SurgePhase
    {
        Ready,
        Attack,
        Hold,
        Release,
        Cooldown,
    }

    /// <summary>
    /// The Surge (GM-17): live strikes add their velocity to a meter that decays linearly; reaching SurgeThreshold
    /// starts an envelope (attack, hold, release) followed by a cooldown, during which the meter stays at 0. Loop
    /// strikes don't feed it. <see cref="Force"/> starts one at once (dev builds: both grips).
    /// </summary>
    public sealed class SurgeMeter
    {
        readonly ReactiveConfig _config;
        float _phaseTime;

        public SurgeMeter(ReactiveConfig config)
        {
            _config = config;
        }

        public event Action SurgeStarted;

        public float Meter { get; private set; }
        public SurgePhase Phase { get; private set; }

        /// <summary>0..1: rises over SurgeAttack, holds, falls over SurgeRelease.</summary>
        public float Envelope { get; private set; }

        public void AddStrike(float velocity01, bool fromLoop)
        {
            if (fromLoop || Phase != SurgePhase.Ready) return;

            Meter += velocity01;
            if (Meter >= _config.SurgeThreshold) Begin();
        }

        public void Force() => Begin();

        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            if (Phase == SurgePhase.Ready)
            {
                Meter = Mathf.Max(0f, Meter - _config.SurgeDecayPerSecond * dt);
                return;
            }

            _phaseTime += dt;
            switch (Phase)
            {
                case SurgePhase.Attack:
                    Envelope = Mathf.Clamp01(_phaseTime / _config.SurgeAttack);
                    if (_phaseTime >= _config.SurgeAttack) Next(SurgePhase.Hold, _config.SurgeAttack);
                    break;
                case SurgePhase.Hold:
                    Envelope = 1f;
                    if (_phaseTime >= _config.SurgeHold) Next(SurgePhase.Release, _config.SurgeHold);
                    break;
                case SurgePhase.Release:
                    Envelope = 1f - Mathf.Clamp01(_phaseTime / _config.SurgeRelease);
                    if (_phaseTime >= _config.SurgeRelease) Next(SurgePhase.Cooldown, _config.SurgeRelease);
                    break;
                case SurgePhase.Cooldown:
                    Envelope = 0f;
                    if (_phaseTime >= _config.SurgeCooldown) Next(SurgePhase.Ready, _config.SurgeCooldown);
                    break;
            }
        }

        public void Clear()
        {
            Meter = 0f;
            Envelope = 0f;
            Phase = SurgePhase.Ready;
            _phaseTime = 0f;
        }

        void Begin()
        {
            Meter = 0f;
            Envelope = 0f;
            Phase = SurgePhase.Attack;
            _phaseTime = 0f;
            SurgeStarted?.Invoke();
        }

        /// <summary>Moves to the next phase, carrying the time past the previous phase's end.</summary>
        void Next(SurgePhase phase, float previousDuration)
        {
            _phaseTime -= previousDuration;
            Phase = phase;
            if (phase == SurgePhase.Release) Envelope = 1f - Mathf.Clamp01(_phaseTime / _config.SurgeRelease);
            else if (phase == SurgePhase.Cooldown || phase == SurgePhase.Ready) Envelope = 0f;
        }
    }
}
