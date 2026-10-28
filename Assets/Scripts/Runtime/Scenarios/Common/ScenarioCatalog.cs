using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>One ScenarioDefinition per ScenarioId, in id order (GM-19).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Scenarios/Scenario Catalog", fileName = "ScenarioCatalog")]
    public sealed class ScenarioCatalog : ScriptableObject
    {
        public ScenarioDefinition[] Scenarios = new ScenarioDefinition[Enum.GetValues(typeof(ScenarioId)).Length];

        public int Count => Scenarios.Length;

        /// <summary>How many scenarios ship in this release (ScenarioDefinition.Shipping).</summary>
        public int ShippingCount
        {
            get
            {
                int count = 0;
                foreach (ScenarioDefinition definition in Scenarios)
                {
                    if (definition != null && definition.Shipping) count++;
                }

                return count;
            }
        }

        public ScenarioDefinition Get(ScenarioId id)
        {
            int index = (int)id;
            return index >= 0 && index < Scenarios.Length ? Scenarios[index] : null;
        }

        /// <summary>The next (+1) or previous (−1) scenario, wrapping around the catalog (GM-25).</summary>
        public ScenarioId Step(ScenarioId current, int direction)
        {
            int count = Mathf.Max(1, Scenarios.Length);
            int next = ((int)current + direction % count + count) % count;
            return (ScenarioId)next;
        }
    }
}
