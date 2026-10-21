using System;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>Loads and unloads scenario scenes (GM-25). The app uses SceneScenarioLoader; tests use a fake.</summary>
    public interface IScenarioLoader
    {
        /// <summary>Loads the scene additively, makes it active, then calls <paramref name="done"/>.</summary>
        void Load(string sceneName, Action done);

        /// <summary>Unloads the scene (if loaded), then calls <paramref name="done"/>.</summary>
        void Unload(string sceneName, Action done);
    }
}
