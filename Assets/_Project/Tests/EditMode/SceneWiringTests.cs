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

        [TestCase("Assets/_Project/Scenes/Bootstrap.unity")]
        [TestCase("Assets/_Project/Scenes/Scenario_SynthHorizon.unity")]
        [TestCase("Assets/_Project/Scenes/Scenario_Abyss.unity")]
        [TestCase("Assets/_Project/Scenes/Scenario_CrystalCavern.unity")]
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

        static void CollectNullReferences(MonoBehaviour behaviour, List<string> missing)
        {
            var serialized = new SerializedObject(behaviour);
            SerializedProperty property = serialized.GetIterator();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (property.propertyPath == "m_Script") continue;

                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                {
                    missing.Add($"{behaviour.gameObject.name}/{behaviour.GetType().Name}.{property.propertyPath}");
                }
            }
        }
    }
}
