using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor
{
    /// <summary>
    /// Starts the Editor on the Bootstrap scene. Play always runs from Bootstrap, whatever scene is open, because the
    /// scenario scenes need its services and Bootstrap loads the shipping scenario itself (TECH-03). When the Editor opens
    /// on an empty Untitled scene, it opens Bootstrap instead (once per Editor session; never in batch mode).
    /// </summary>
    [InitializeOnLoad]
    public static class BootstrapSceneStartup
    {
        const string OpenedThisSessionKey = "NeonMarimba.BootstrapOpened";

        static BootstrapSceneStartup()
        {
            // After the domain reload, so the AssetDatabase can load the scene asset.
            EditorApplication.delayCall += Apply;
        }

        static void Apply()
        {
            var bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(SetupProject.BootstrapScenePath);
            if (bootstrap == null) return;

            EditorSceneManager.playModeStartScene = bootstrap;

            if (Application.isBatchMode || SessionState.GetBool(OpenedThisSessionKey, false)) return;
            SessionState.SetBool(OpenedThisSessionKey, true);

            Scene active = SceneManager.GetActiveScene();
            bool untitled = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(active.path) && !active.isDirty;
            if (untitled && !EditorApplication.isPlayingOrWillChangePlaymode) EditorSceneManager.OpenScene(SetupProject.BootstrapScenePath);
        }
    }
}
