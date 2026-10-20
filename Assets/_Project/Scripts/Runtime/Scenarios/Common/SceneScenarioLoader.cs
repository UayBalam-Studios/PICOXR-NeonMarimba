using System;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>Loads scenario scenes additively and makes them active; unloads them asynchronously (GM-25, TECH-03).</summary>
    public sealed class SceneScenarioLoader : IScenarioLoader
    {
        public void Load(string sceneName, Action done)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (load == null)
            {
                Log.Error($"Scenario scene '{sceneName}' isn't in Build Settings.");
                done();
                return;
            }

            load.completed += _ =>
            {
                Scene scene = SceneManager.GetSceneByName(sceneName);
                if (scene.IsValid()) SceneManager.SetActiveScene(scene);
                Log.Info($"Scenario '{sceneName}' loaded and active.");
                done();
            };
        }

        public void Unload(string sceneName, Action done)
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            AsyncOperation unload = scene.IsValid() && scene.isLoaded ? SceneManager.UnloadSceneAsync(scene) : null;
            if (unload == null)
            {
                done();
                return;
            }

            unload.completed += _ => done();
        }
    }
}
