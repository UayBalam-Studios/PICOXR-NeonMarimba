using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Abyss
{
    /// <summary>
    /// The Abyss Surge set piece (GM-21): once per Surge a manta glides overhead along a straight path, then hides.
    /// </summary>
    public sealed class MantaPass : MonoBehaviour
    {
        [SerializeField] Renderer[] _renderers = System.Array.Empty<Renderer>();

        ReactiveGlobals _globals;
        float _elapsed = -1f;

        void Start()
        {
            SetVisible(false);
            if (GameServices.Registry.TryGet(out _globals)) _globals.Surge.SurgeStarted += OnSurgeStarted;
        }

        void OnDestroy()
        {
            if (_globals != null) _globals.Surge.SurgeStarted -= OnSurgeStarted;
        }

        void OnSurgeStarted()
        {
            _elapsed = 0f;
            Place(0f);
            SetVisible(true);
        }

        void Update()
        {
            if (_elapsed < 0f) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = _elapsed / AbyssLayout.MantaSeconds;
            if (t >= 1f)
            {
                _elapsed = -1f;
                SetVisible(false);
                return;
            }

            Place(t);
        }

        void Place(float t)
        {
            Vector3 direction = AbyssLayout.MantaEnd - AbyssLayout.MantaStart;
            transform.SetLocalPositionAndRotation(AbyssLayout.MantaStart + direction * t, Quaternion.LookRotation(direction.normalized));
        }

        void SetVisible(bool visible)
        {
            foreach (Renderer r in _renderers) r.enabled = visible;
        }
    }
}
