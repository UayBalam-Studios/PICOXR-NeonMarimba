using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// The 96 drones (GM-20, the demo's quadcopters), in plain C#: each drifts around its home (SelvaLacandonaLayout.Drones)
    /// on a slow Lissajous path that widens in Idle, bobbing as it hovers; it turns its nose toward where it flies, banks
    /// into its turns and dips its nose with its speed. Its lamps glow with its set's channel (set A on click, B on
    /// brilliance, C on onset, the demo's AR_Firefly rows): the lamps' material in the shader, the halo at its nose from
    /// <see cref="Brightness"/>. Each strike makes it hop as the strike's ripple reaches it (<see cref="Hop"/>, GM-18). Every
    /// method returns a value: no allocations per frame.
    /// </summary>
    public sealed class DroneField
    {
        public static readonly int[] SetChannels = { 5, 4, 7 };   // click, brilliance, onset

        const float BobHz = 0.9f;
        const float Bob = 0.025f;          // the hover's bob (m)
        const float MaxBank = 25f;         // degrees
        const float MaxPitch = 12f;
        const float HopHz = 1.2f;          // the hop's spring: up, a little below, settled within a second
        const float HopTau = 0.35f;

        readonly Vector3[] _homes;
        readonly int[] _sets;
        readonly float[] _phases;
        readonly float _drift, _idleDrift, _hz, _bankPerAcceleration, _pitchPerSpeed;

        public int Count => _homes.Length;

        public DroneField(Vector3[] homes, int[] sets, float[] phases, float drift, float idleDrift, float hz,
            float bankPerAcceleration = 60f, float pitchPerSpeed = 25f)
        {
            _homes = homes;
            _sets = sets;
            _phases = phases;
            _drift = drift;
            _idleDrift = idleDrift;
            _hz = hz;
            _bankPerAcceleration = bankPerAcceleration;
            _pitchPerSpeed = pitchPerSpeed;
        }

        public int Set(int i) => _sets[i];

        float Reach(float idle) => _drift + _idleDrift * Mathf.Clamp01(idle);

        float Phase(int i, float time) => 2f * Mathf.PI * (_hz * time + _phases[i]);

        /// <summary>Drone i's position at <paramref name="time"/> with the Idle level <paramref name="idle"/> (0..1).</summary>
        public Vector3 Position(int i, float time, float idle)
        {
            float t = Phase(i, time);
            float bob = Bob * Mathf.Sin(2f * Mathf.PI * (BobHz * time + 3.7f * _phases[i]));
            return _homes[i] + new Vector3(Mathf.Sin(t), 0.5f * Mathf.Sin(1.7f * t + 1.3f), Mathf.Sin(1.3f * t + 0.7f)) * Reach(idle)
                + new Vector3(0f, bob, 0f);
        }

        /// <summary>Drone i's velocity along its path (m/s), the hover's bob left out.</summary>
        public Vector3 Velocity(int i, float time, float idle)
        {
            float t = Phase(i, time);
            float w = 2f * Mathf.PI * _hz * Reach(idle);
            return new Vector3(Mathf.Cos(t), 0.85f * Mathf.Cos(1.7f * t + 1.3f), 1.3f * Mathf.Cos(1.3f * t + 0.7f)) * w;
        }

        /// <summary>Drone i's acceleration along its path (m/s²).</summary>
        public Vector3 Acceleration(int i, float time, float idle)
        {
            float t = Phase(i, time);
            float w = 2f * Mathf.PI * _hz;
            return new Vector3(-Mathf.Sin(t), -1.445f * Mathf.Sin(1.7f * t + 1.3f), -1.69f * Mathf.Sin(1.3f * t + 0.7f))
                * (w * w * Reach(idle));
        }

        /// <summary>
        /// Drone i's hop at <paramref name="time"/>, −1..1: each strike's damped bounce (ReactiveEmissionModel.StrikeBounce,
        /// NM_StrikeBounce's mirror) from when its ripple reaches the drone's home, so the swarm jumps outward from the mallets
        /// in a wave and settles. <paramref name="origins"/> and <paramref name="notes"/> are RippleBuffer's.
        /// </summary>
        public float Hop(int i, Vector4[] origins, Vector4[] notes, float time, float rippleSpeed) =>
            ReactiveEmissionModel.StrikeBounce(origins, notes, time, ReactiveEmissionModel.MatchAny, 0f, HopHz, HopTau, 0f, true,
                _homes[i], rippleSpeed);

        /// <summary>Drone i's halo strength: lerp(idle, peak × 0.45, drive) × a flicker of ±20 %, from its set's channel.</summary>
        public float Brightness(int i, float[] channels, float idleLevel, float peak, float time)
        {
            int channel = SetChannels[_sets[i]];
            float value = channel < channels.Length ? channels[channel] : 0f;
            float drive = Mathf.Pow(Mathf.Clamp01(value), 1.4f);
            float flicker = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * (0.7f * time + 3.1f * _phases[i]));
            return Mathf.Lerp(idleLevel, peak * 0.45f, drive) * flicker;
        }

        /// <summary>
        /// Drone i's attitude: its nose along its horizontal velocity, banked into the turn (the acceleration across its
        /// heading) and pitched down with its speed, both limited.
        /// </summary>
        public Quaternion Attitude(int i, float time, float idle)
        {
            Vector3 velocity = Velocity(i, time, idle);
            var flat = new Vector2(velocity.x, velocity.z);
            float speed = flat.magnitude;
            float yaw = speed > 1e-5f ? Mathf.Atan2(flat.x, flat.y) * Mathf.Rad2Deg : 0f;
            Vector3 acceleration = Acceleration(i, time, idle);
            // The acceleration toward the drone's right (heading turned 90° clockwise seen from above).
            float lateral = speed > 1e-5f ? (acceleration.x * flat.y - acceleration.z * flat.x) / speed : 0f;
            float bank = Mathf.Clamp(-lateral * _bankPerAcceleration, -MaxBank, MaxBank);
            float pitch = Mathf.Clamp(speed * _pitchPerSpeed, 0f, MaxPitch);
            return Quaternion.Euler(pitch, yaw, bank);
        }
    }
}
