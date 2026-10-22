using NUnit.Framework;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The setup-built UI prefabs keep the state they show, so runtime changes redraw them correctly.</summary>
    public class UiPrefabTests
    {
        [Test]
        public void Segmented_SelectAnother_OnlyThatSegmentHighlighted()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/OptionsPanel.prefab");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                // Range: the prefab shows Compact selected; a saved Standard is selected when the panel opens.
                var range = instance.transform.Find("Canvas/PageInstrument/Control0").GetComponent<UiSegmented>();
                range.Select(1, false);
                for (int i = 0; i < range.Count; i++)
                {
                    Color face = range.transform.Find($"Segment{i}/Face").GetComponent<Image>().color;
                    Assert.AreEqual(i == 1, face.a > 0.5f, $"segment {i}");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
