using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Flies TrailRenderers from a preallocated pool (shooting stars and similar one-shots): each spawn moves a trail
    /// at a constant velocity for its lifetime, then stops emitting so the trail fades. At most MaxPerSecond spawns;
    /// extra requests are dropped. No Instantiate after boot (TECH-09), no allocations.
    /// </summary>
    public sealed class TrailSpawner : MonoBehaviour
    {
        [SerializeField] TrailRenderer[] _trails = System.Array.Empty<TrailRenderer>();
        [SerializeField] float _maxPerSecond = 8f;

        OneShotPool<TrailRenderer> _pool;
        Vector3[] _velocities;
        float[] _remaining;
        float _sinceSpawn = float.MaxValue;

        public float MaxPerSecond
        {
            get => _maxPerSecond;
            set => _maxPerSecond = value;
        }

        void Awake()
        {
            _pool = new OneShotPool<TrailRenderer>(_trails);
            _velocities = new Vector3[_trails.Length];
            _remaining = new float[_trails.Length];
            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }

        /// <summary>Starts a trail at <paramref name="position"/>; returns false when rate-limited.</summary>
        public bool TrySpawn(Vector3 position, Vector3 velocity, float lifetime, Color color)
        {
            if (_sinceSpawn < 1f / Mathf.Max(0.001f, _maxPerSecond)) return false;

            _sinceSpawn = 0f;
            TrailRenderer trail = _pool.Next(out int index);
            trail.emitting = false;
            trail.transform.position = position;
            trail.Clear();
            trail.startColor = color;
            Color end = color;
            end.a = 0f;
            trail.endColor = end;
            trail.emitting = true;
            _velocities[index] = velocity;
            _remaining[index] = lifetime;
            return true;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _sinceSpawn += dt;
            for (int i = 0; i < _remaining.Length; i++)
            {
                if (_remaining[i] <= 0f) continue;

                TrailRenderer trail = _pool[i];
                trail.transform.position += _velocities[i] * dt;
                _remaining[i] -= dt;
                if (_remaining[i] <= 0f) trail.emitting = false;
            }
        }
    }
}
