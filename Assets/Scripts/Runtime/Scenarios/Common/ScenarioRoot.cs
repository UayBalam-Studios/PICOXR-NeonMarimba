using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Root of a scenario scene (GM-19). Registers itself (its ScenarioId, definition and reactors) with the registry
    /// in Awake and unregisters in OnDestroy, so services find the active scenario without runtime Find* (TECH-04).
    /// On enable it applies its definition's palette and stars to the reactive globals.
    /// </summary>
    public sealed class ScenarioRoot : MonoBehaviour
    {
        [SerializeField] ScenarioDefinition _definition;

        [Tooltip("This scene's reactor components (lane elements, register elements, one-shots, Surge, Idle).")]
        [SerializeField] Behaviour[] _reactors = System.Array.Empty<Behaviour>();

        public ScenarioDefinition Definition => _definition;
        public ScenarioId Id => _definition.Id;
        public Behaviour[] Reactors => _reactors;

        void Awake()
        {
            if (GameServices.Registry.TryGet(out ScenarioRoot existing) && existing != this)
            {
                Log.Warning($"ScenarioRoot '{name}' replaces '{existing.name}' in the registry.");
                GameServices.Registry.Unregister<ScenarioRoot>();
            }

            if (!GameServices.Registry.TryGet(out ScenarioRoot _)) GameServices.Registry.Register(this);
        }

        void OnEnable()
        {
            if (GameServices.Registry.TryGet(out ReactiveGlobals globals)) globals.ApplyScenario(_definition);
        }

        void OnDestroy()
        {
            if (GameServices.Registry.TryGet(out ScenarioRoot current) && current == this)
            {
                GameServices.Registry.Unregister<ScenarioRoot>();
            }
        }
    }
}
