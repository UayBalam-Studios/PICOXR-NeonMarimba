using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The app icon in the Player Settings (store art, kit/Store/AppIcon.py, exported under Assets/Art/Store): the
    /// 1024 px master is the default icon, and every slot of Android's legacy, round and adaptive icons gets the export
    /// drawn at that slot's size (adaptive: the background on layer 0, the emblem on layer 1). Idempotent: it sets only
    /// what differs. Phase 0 runs it with the rest of the app's identity.
    /// </summary>
    public static class AppIconSetup
    {
        public const string MasterPath = "Assets/Art/Store/AppIcon.png";
        public const string AndroidFolder = "Assets/Art/Store/Android/";

        /// <summary>Android's icon kinds and the export prefix of each of their layers, in layer order.</summary>
        public static readonly (PlatformIconKind kind, string[] layers)[] AndroidKinds =
        {
            (AndroidPlatformIconKind.Adaptive, new[] { "AdaptiveBack", "AdaptiveFore" }),
            (AndroidPlatformIconKind.Round, new[] { "Round" }),
            (AndroidPlatformIconKind.Legacy, new[] { "Legacy" }),
        };

        public static string ExportPath(string layer, int size) => $"{AndroidFolder}{layer}_{size}.png";

        [MenuItem("Tools/NeonMarimba/Setup/App Icon")]
        public static void Run()
        {
            Apply();
            AssetDatabase.SaveAssets();
        }

        public static void Apply()
        {
            var master = AssetDatabase.LoadAssetAtPath<Texture2D>(MasterPath);
            if (master == null)
            {
                Debug.LogError($"[Setup] {MasterPath} is missing: build the art first (ArtSource/Blender/build_all.py).");
                return;
            }

            Texture2D[] defaults = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (defaults.Length != 1 || defaults[0] != master)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { master }, IconKind.Any);
            }

            int changed = 0;
            foreach ((PlatformIconKind kind, string[] layers) in AndroidKinds) changed += Fill(kind, layers);
            Debug.Log($"[Setup] App icon: the default icon and Android's legacy, round and adaptive icons ({changed} slot layers changed).");
        }

        static int Fill(PlatformIconKind kind, string[] layers)
        {
            PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            int changed = 0;
            foreach (PlatformIcon slot in slots)
            {
                if (slot.maxLayerCount != layers.Length)
                {
                    Debug.LogError($"[Setup] App icon: {kind} slots take {slot.maxLayerCount} layers, expected {layers.Length}.");
                    return 0;
                }

                for (int layer = 0; layer < layers.Length; layer++)
                {
                    string path = ExportPath(layers[layer], slot.width);
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture == null)
                    {
                        Debug.LogError($"[Setup] App icon: {path} is missing for the {slot.width} px {kind} slot.");
                        return 0;
                    }

                    if (slot.GetTexture(layer) == texture) continue;
                    slot.SetTexture(texture, layer);
                    changed++;
                }
            }

            if (changed > 0) PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            return changed;
        }
    }
}
