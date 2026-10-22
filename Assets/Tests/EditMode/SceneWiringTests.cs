using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Every serialized object reference on the project's own components in the setup-built scenes must be wired.
    /// (A null config shipped once because a setup script wired assets that a scene load had unloaded.)
    /// </summary>
    public class SceneWiringTests
    {
        const string ProjectNamespace = "UayBalam.NeonMarimba";

        [TestCase("Assets/Scenes/Bootstrap.unity")]
        [TestCase("Assets/Scenes/Scenario_SynthHorizon.unity")]
        [TestCase("Assets/Scenes/Scenario_Abyss.unity")]
        [TestCase("Assets/Scenes/Scenario_CrystalCavern.unity")]
        [TestCase("Assets/Scenes/Scenario_Selva.unity")]
        [TestCase("Assets/Scenes/Scenario_Celestial.unity")]
        public void ProjectComponents_HaveNoNullReferences(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var missing = new List<string>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (behaviour == null || behaviour.GetType().Namespace == null ||
                            !behaviour.GetType().Namespace.StartsWith(ProjectNamespace)) continue;

                        CollectNullReferences(behaviour, missing);
                    }
                }

                Assert.IsEmpty(missing, $"Unwired references in {scenePath}:\n" + string.Join("\n", missing));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BuildScenes_BootstrapThenScenariosInIdOrder()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            var ids = (Scenarios.Common.ScenarioId[])System.Enum.GetValues(typeof(Scenarios.Common.ScenarioId));
            Assert.AreEqual(1 + ids.Length, scenes.Length);
            Assert.AreEqual("Assets/Scenes/Bootstrap.unity", scenes[0].path);
            foreach (Scenarios.Common.ScenarioId id in ids)
            {
                Assert.AreEqual($"Assets/Scenes/Scenario_{id}.unity", scenes[(int)id + 1].path, id.ToString());
                Assert.IsTrue(scenes[(int)id + 1].enabled);
            }
        }

        [Test]
        public void EditorStartScene_IsBuildScene0()
        {
            // BootstrapSceneStartup opens and plays from this path.
            Assert.AreEqual(EditorBuildSettings.scenes[0].path, Editor.Setup.SetupPhase0.BootstrapScenePath);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(Editor.Setup.SetupPhase0.BootstrapScenePath));
        }

        static void CollectNullReferences(MonoBehaviour behaviour, List<string> missing)
        {
            var serialized = new SerializedObject(behaviour);
            SerializedProperty property = serialized.GetIterator();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = true;

                // Fields a project type inherits from Unity's own components (UiButton : Button, with m_Navigation,
                // m_SpriteState, ...) are optional by design; project fields are named _camelCase.
                if (property.depth == 0 && property.name.StartsWith("m_"))
                {
                    enterChildren = false;
                    continue;
                }

                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                {
                    missing.Add($"{behaviour.gameObject.name}/{behaviour.GetType().Name}.{property.propertyPath}");
                }
            }
        }
    }
}
