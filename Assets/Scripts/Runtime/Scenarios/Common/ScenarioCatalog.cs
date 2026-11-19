using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>One ScenarioDefinition per ScenarioId, in catalog order (GM-19); looked up by each definition's Id, since
    /// the ids aren't contiguous (ScenarioId).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Scenarios/Scenario Catalog", fileName = "ScenarioCatalog")]
    public sealed class ScenarioCatalog : ScriptableObject
    {
        public ScenarioDefinition[] Scenarios = Array.Empty<ScenarioDefinition>();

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
            int index = IndexOf(id);
            return index >= 0 ? Scenarios[index] : null;
        }

        /// <summary>The next (+1) or previous (−1) scenario, wrapping around the catalog (GM-25).</summary>
        public ScenarioId Step(ScenarioId current, int direction)
        {
            int count = Scenarios.Length;
            if (count == 0) return current;
            int index = Mathf.Max(0, IndexOf(current));
            return Scenarios[((index + direction) % count + count) % count].Id;
        }

        int IndexOf(ScenarioId id)
        {
            for (int i = 0; i < Scenarios.Length; i++)
            {
                if (Scenarios[i] != null && Scenarios[i].Id == id) return i;
            }

            return -1;
        }
    }
}
