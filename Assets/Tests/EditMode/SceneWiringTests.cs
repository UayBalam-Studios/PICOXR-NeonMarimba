using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UayBalam.NeonMarimba.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Every serialized object reference on the project's own components in the setup-built scenes must be wired, except
    /// fields marked [OptionalReference]. (A null config shipped once because a setup script wired assets that a scene
    /// load had unloaded.)
    /// </summary>
    public class SceneWiringTests
    {
        const string ProjectNamespace = "UayBalam.NeonMarimba";

        [TestCase("Assets/Scenes/Bootstrap.unity")]
        [TestCase("Assets/Scenes/Scenario_Selva.unity")]
        [TestCase("Assets/Scenes/Scenario_Pakal.unity")]
        [TestCase("Assets/Scenes/Scenario_Kiosco.unity")]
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

        /// <summary>
        /// UI-15: XRI's UI raycast skips graphics on layers outside the far caster's mask, so every ray must reach the Menu
        /// layer (the pause menu, Options, Songs, the tour card) as well as the UI layer. (The playtest after the tour
        /// feature: no ray on the pause menu and no way to press an option.)
        /// </summary>
        [Test]
        public void Bootstrap_EveryRayReachesEveryMenu()
        {
            Scene scene = EditorSceneManager.OpenScene(Editor.Setup.SetupProject.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                List<string> problems = Editor.Setup.SetupMenuRay.MissingRayLayers(scene);
                Assert.IsEmpty(problems, string.Join("\n", problems));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EditorStartScene_IsBuildScene0()
        {
            // BootstrapSceneStartup opens and plays from this path.
            Assert.AreEqual(EditorBuildSettings.scenes[0].path, Editor.Setup.SetupProject.BootstrapScenePath);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(Editor.Setup.SetupProject.BootstrapScenePath));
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

                if (property.depth == 0 && IsOptional(behaviour.GetType(), property.name))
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

        static bool IsOptional(Type type, string fieldName)
        {
            for (; type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field.IsDefined(typeof(OptionalReferenceAttribute), false);
            }

            return false;
        }
    }
}
