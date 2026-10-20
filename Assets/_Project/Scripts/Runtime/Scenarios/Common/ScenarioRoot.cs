using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Root of a scenario scene. Registers itself while loaded so services find the active scenario without
    /// runtime Find* (TECH-04). Phase 3 extends it with the scenario contract (GM-19).
    /// </summary>
    public sealed class ScenarioRoot : MonoBehaviour
    {
        void OnEnable()
        {
            if (GameServices.Registry.TryGet(out ScenarioRoot existing) && existing != this)
            {
                Log.Warning($"ScenarioRoot '{name}' replaces '{existing.name}' in the registry.");
                GameServices.Registry.Unregister<ScenarioRoot>();
            }

            if (!GameServices.Registry.TryGet(out ScenarioRoot _)) GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out ScenarioRoot current) && current == this)
            {
                GameServices.Registry.Unregister<ScenarioRoot>();
            }
        }
    }
}
