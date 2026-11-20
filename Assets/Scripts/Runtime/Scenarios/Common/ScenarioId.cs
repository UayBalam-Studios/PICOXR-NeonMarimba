namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// The worlds (GM-19). Each keeps its number for good: saves (LastScenario, the visited mask), the world select's list
    /// and the layout seeds (ScenarioDefinition.DefaultSeed: Selva's 3007, Pakal's 5007, Kiosco's 6007) store or derive
    /// from it. 0–2 and 4 were v1's Synth Horizon, Abyss, Crystal Cavern and Celestial, removed from the project; new worlds
    /// take numbers from 7 on.
    /// </summary>
    public enum ScenarioId
    {
        Selva = 3,
        Pakal = 5,
        Kiosco = 6,
    }
}
