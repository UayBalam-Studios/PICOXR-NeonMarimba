using System.Reflection;
using NUnit.Framework;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The setup-built V2 UI prefabs (UI-01 – UI-12): every panel exists with its view fully wired, at the configured
    /// canvas scale, in the UI-11 typefaces with every glyph it shows; groups keep the selection they show.
    /// </summary>
    public class UiPrefabTests
    {
        const string Folder = "Assets/Prefabs/UI/";

        static readonly string[] Panels =
        {
            "SafetyPanel", "HeightSetupPanel", "ScenarioSelectPanel", "PauseMenu", "OptionsPanel", "Notice", "TitleCard", "ResonadorPanel",
            "LooperConsole", "SongsPanel", "LessonStand", "LessonCue",
        };

        static GameObject Load(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
            Assert.IsNotNull(prefab, name);
            return prefab;
        }

        [Test]
        public void EveryPanel_ViewFullyWired([ValueSource(nameof(Panels))] string name)
        {
            GameObject prefab = Load(name);
            MonoBehaviour view = null;
            foreach (MonoBehaviour behaviour in prefab.GetComponents<MonoBehaviour>())
            {
                if (behaviour.GetType().Namespace == typeof(PanelView).Namespace) view = behaviour;
            }

            Assert.IsNotNull(view, $"{name} has its view");
            var serialized = new SerializedObject(view);
            SerializedProperty property = serialized.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script") continue;

                // [OptionalReference] fields may stay empty in the prefab (the scene wires them).
                FieldInfo field = view.GetType().GetField(property.propertyPath.Split('.')[0], BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null && field.GetCustomAttribute<OptionalReferenceAttribute>() != null) continue;

                Assert.IsNotNull(property.objectReferenceValue, $"{name}.{property.propertyPath}");
            }
        }

        [Test]
        public void Canvases_AtTheConfiguredScale()
        {
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            Assert.AreEqual(UIConfig.CurrentVersion, ui.Version);
            Assert.AreEqual(0.00125f, ui.CanvasScale, 1e-7f, "1 unit = 1 mockup px = 1.25 mm");

            foreach (string name in Panels)
            {
                Transform canvas = Load(name).transform.Find("Canvas");
                float expected = name == "ResonadorPanel" ? ui.ResonadorScale : name == "LooperConsole" ? ui.LooperScale : ui.CanvasScale;
                Assert.AreEqual(expected, canvas.localScale.x, 1e-7f, name);
            }

            Assert.AreEqual(700f, ui.LooperSize.x * ui.LooperScale * 1000f, 1f, "the looper console is 700 mm wide (UI-08)");
            Assert.GreaterOrEqual(ui.ConsoleMinButtonUnits * ui.LooperScale * 1000f, 50f, "its smallest target is 50 mm or more (UI-01)");
            Assert.AreEqual(700f, ui.ResonadorSize.x * ui.ResonadorScale * 1000f, 1f, "the RESONADOR is 700 mm wide (UI-12)");

            Transform plate = Load("HeightSetupPanel").transform.Find("Plate/Canvas");
            Assert.AreEqual(ui.PlateScale, plate.localScale.x, 1e-7f, "the readout plate");
            Assert.AreEqual(440f, ui.PlateSize.x * ui.PlateScale * 1000f, 1f, "the plate is 440 mm wide (UI-03)");
        }

        [Test]
        public void Texts_UseTheThemeFonts_EveryGlyphAvailable()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/Config/UITheme.asset");
            var localization = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(SetupLanguages.ConfigPath);
            foreach (string name in Panels)
            {
                foreach (TMP_Text text in Load(name).GetComponentsInChildren<TMP_Text>(true))
                {
                    TMP_FontAsset font = text.font;
                    // UI-18: the language picker's 中文 is always in its Chinese face.
                    bool languageFace = localization != null && System.Array.Exists(localization.Fonts, s => s.Title == font || s.Body == font || s.Mono == font);
                    Assert.IsTrue(font == theme.TitleFont || font == theme.BodyFont || font == theme.MonoFont || languageFace, $"{name}/{text.name} uses {font}");
                    foreach (char c in text.text)
                    {
                        if (char.IsWhiteSpace(c)) continue;
                        Assert.IsTrue(font.HasCharacter(c, true), $"{name}/{text.name}: '{c}' (U+{(int)c:X4}) in {font.name} or its fallback");
                    }
                }
            }
        }

        /// <summary>UI-01: every console control's poke and ray target (its raycast graphics together) is at least 54 units each way.</summary>
        [Test]
        public void LooperConsole_TargetsAtLeastMinimum()
        {
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            GameObject instance = Object.Instantiate(Load("LooperConsole"));
            try
            {
                Transform canvas = instance.transform.Find("Canvas");
                Selectable[] controls = instance.GetComponentsInChildren<Selectable>(true);
                Assert.AreEqual(12, controls.Length, "REC, UNDO, CLEAR, PLAY/STOP, the metronome toggle, BPM − and +, and BEAT's five");
                var corners = new Vector3[4];
                foreach (Selectable control in controls)
                {
                    Vector2 min = Vector2.positiveInfinity;
                    Vector2 max = Vector2.negativeInfinity;
                    foreach (Graphic graphic in control.GetComponentsInChildren<Graphic>(true))
                    {
                        if (!graphic.raycastTarget) continue;

                        graphic.rectTransform.GetWorldCorners(corners);
                        foreach (Vector3 corner in corners)
                        {
                            Vector3 local = canvas.InverseTransformPoint(corner);
                            min = Vector2.Min(min, local);
                            max = Vector2.Max(max, local);
                        }
                    }

                    Vector2 size = max - min;
                    Assert.GreaterOrEqual(size.x, ui.ConsoleMinButtonUnits - 0.01f, $"{control.name} width");
                    Assert.GreaterOrEqual(size.y, ui.ConsoleMinButtonUnits - 0.01f, $"{control.name} height");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void LooperConsole_StatusTextsHaveTheirGlyphs()
        {
            TMP_Text chip = Load("LooperConsole").transform.Find("Canvas/Chip/Text").GetComponent<TMP_Text>();
            var format = new LooperFormat(4);
            LoopState[] states = { LoopState.Empty, LoopState.Armed, LoopState.Recording, LoopState.Overdubbing, LoopState.Playing, LoopState.Stopped };
            foreach (LoopState state in states)
            {
                foreach (char c in format.Status(state, 4))
                {
                    if (!char.IsWhiteSpace(c)) Assert.IsTrue(chip.font.HasCharacter(c, true), $"'{c}' (U+{(int)c:X4}) in {chip.font.name}");
                }
            }
        }

        /// <summary>UI-14: the stand's buttons are 64 units tall (80 mm), at least UI-01's minimum; the cue takes no ray.</summary>
        [Test]
        public void LessonStand_ButtonsAtLeast64Units_CueRayTransparent()
        {
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            GameObject stand = Load("LessonStand");
            UiButton[] buttons = stand.GetComponentsInChildren<UiButton>(true);
            Assert.AreEqual(14, buttons.Length,
                "Hear again, Restart, End lesson; Not now, Start; Play again, Listen, Done; Skip step, End tour; Play freely, Learn a song; Skip tour, Start tour");
            foreach (UiButton button in buttons)
            {
                Vector2 size = ((RectTransform)button.transform).sizeDelta;
                Assert.GreaterOrEqual(size.y, 64f, button.name);
                Assert.GreaterOrEqual(size.y * ui.CanvasScale * 1000f, ui.MinButtonSizeMm - 0.01f, button.name);
            }

            Assert.AreEqual(750f, ui.LessonStandSize.x * ui.CanvasScale * 1000f, 1f, "the stand is 750 mm wide (UI-14)");
            Assert.IsNull(Load("LessonCue").GetComponentInChildren<UnityEngine.EventSystems.BaseRaycaster>(true), "the cue is ray-transparent");
            Assert.IsNotNull(stand.GetComponentInChildren<UnityEngine.EventSystems.BaseRaycaster>(true), "the stand is poked and pointed at");
            Assert.AreEqual(LessonStandView.StepCount, stand.transform.Find("Canvas/Steps").childCount, "a dot per tour step");
        }

        /// <summary>UI-15, UI-17: the pause menu, Options, Songs and the tour card are on the Menu layer, drawn over the world.</summary>
        [Test]
        public void Menus_OnTheMenuLayer_TourCardButtonsAtLeast64Units()
        {
            int menu = LayerMask.NameToLayer(SetupTour.MenuLayerName);
            Assert.GreaterOrEqual(menu, 0, "the Menu layer exists");
            foreach (string name in SetupTour.MenuPrefabs)
            {
                foreach (Transform t in Load(name).GetComponentsInChildren<Transform>(true))
                {
                    Assert.AreEqual(menu, t.gameObject.layer, $"{name}/{t.name}");
                }
            }

            foreach (UiButton button in Load(SetupTour.TourCardPrefab).GetComponentsInChildren<UiButton>(true))
            {
                Assert.GreaterOrEqual(((RectTransform)button.transform).sizeDelta.y, 64f, button.name);
            }

            Assert.IsNull(Load(SetupTour.MenuHintPrefab).GetComponentInChildren<UnityEngine.EventSystems.BaseRaycaster>(true),
                "the menu hint is ray-transparent");
            Assert.AreEqual(LayerMask.NameToLayer("UI"), Load("SafetyPanel").layer, "the safety notice stays in the world");
        }

        [Test]
        public void SongsPanel_OneRowPerSong_WarmupAndBack()
        {
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>("Assets/Config/Demo/DemoConfig.asset");
            var view = new SerializedObject(Load("SongsPanel").GetComponent<SongsPanelView>());
            Assert.AreEqual(config.Songs.Length, view.FindProperty("_listen").arraySize);
            Assert.AreEqual(config.Songs.Length, view.FindProperty("_learn").arraySize);
            Assert.AreEqual(config.Songs.Length, view.FindProperty("_learntTags").arraySize);
            Transform face = Load("SongsPanel").transform.Find("Canvas/Face");
            for (int i = 0; i < config.Songs.Length; i++)
            {
                Assert.AreEqual(config.Songs[i].Title, face.Find($"Row{i}/Title").GetComponent<TMP_Text>().text, "in DemoConfig's order");
                Assert.IsFalse(face.Find($"Row{i}/Learnt").gameObject.activeSelf, "LEARNT shows only once its lesson was played");
            }

            Assert.IsNull(face.Find($"Row{config.Songs.Length}"));
        }

        [Test]
        public void SharpAndArrows_ComeFromTheSymbolsFallback()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/Config/UITheme.asset");
            foreach (TMP_FontAsset font in new[] { theme.TitleFont, theme.BodyFont, theme.MonoFont })
            {
                foreach (char c in "♯↕←→↑↓·×")
                {
                    Assert.IsTrue(font.HasCharacter(c, true), $"{font.name}: '{c}'");
                }
            }
        }

        [Test]
        public void Group_SelectAnother_OnlyThatCardHighlighted()
        {
            GameObject instance = Object.Instantiate(Load("OptionsPanel"));
            try
            {
                // Key: the prefab shows C selected; a saved key is selected when the panel opens.
                var keys = instance.transform.Find("Canvas/PagePractice/Keys").GetComponent<UiSegmented>();
                Assert.AreEqual(12, keys.Count);
                keys.Select(3, false);
                for (int i = 0; i < keys.Count; i++)
                {
                    Color fill = keys.transform.Find($"Key{i}/Body/Fill").GetComponent<Image>().color;
                    Assert.AreEqual(i == 3, fill.r > 0.9f, $"key {i}: Low when selected, faint Presence otherwise");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void ChooseAWorld_OneCardPerShippingWorld()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>("Assets/Config/ScenarioCatalog.asset");
            GameObject select = Load("ScenarioSelectPanel");
            var view = select.GetComponent<ScenarioSelectPanelView>();
            var serialized = new SerializedObject(view);
            Assert.AreEqual(catalog.ShippingCount, serialized.FindProperty("_tiles").arraySize, "v2.2: Selva Lacandona, Tumba de Pakal and Kiosco de Jovel");
            Assert.AreEqual((int)ScenarioId.Selva, serialized.FindProperty("_worlds").GetArrayElementAtIndex(0).intValue);
            Assert.AreEqual((int)ScenarioId.Pakal, serialized.FindProperty("_worlds").GetArrayElementAtIndex(1).intValue);
            Assert.AreEqual((int)ScenarioId.Kiosco, serialized.FindProperty("_worlds").GetArrayElementAtIndex(2).intValue);
            // Each card draws its own world (the mockup's pictures): the temple, the crypt, the kiosk.
            Assert.IsNotNull(select.transform.Find("Canvas/Tile0/Body/Thumbnail/Mandala"), "Selva: the mandala over the temple");
            Assert.IsNotNull(select.transform.Find("Canvas/Tile1/Body/Thumbnail/Lid"), "Pakal: the lid under the mask");
            Assert.IsNotNull(select.transform.Find("Canvas/Tile2/Body/Thumbnail/Dome"), "Kiosco: the onion dome");
            Assert.IsNull(select.transform.Find("Canvas/Tile2/Body/Thumbnail/Mandala"), "no other world's shapes on a card");
            Assert.IsNull(select.transform.Find($"Canvas/Tile{catalog.ShippingCount}"), "no hidden cards for worlds that don't ship");
            StringAssert.StartsWith("All three are open from the start.", select.transform.Find("Canvas/Line").GetComponent<TMPro.TextMeshProUGUI>().text, "UI-04's line");

            var pause = new SerializedObject(Load("PauseMenu").GetComponent<PauseMenuView>());
            Assert.IsNotNull(pause.FindProperty("_eyebrow").objectReferenceValue, "the eyebrow follows the current world");

            Transform worlds = Load("PauseMenu").transform.Find("Canvas/Menu/Worlds");
            Assert.IsTrue(worlds.gameObject.activeSelf, "Pause › Choose world opens it");
        }

        [Test]
        public void Options_RailAndPages_InMockupOrder()
        {
            Transform canvas = Load("OptionsPanel").transform.Find("Canvas");
            string[] pages = { "PagePractice", "PageInstrument", "PageVisuals", "PageSound", "PageComfort" };
            for (int i = 0; i < pages.Length; i++)
            {
                Assert.IsNotNull(canvas.Find(pages[i]), pages[i]);
                Assert.AreEqual(i == 0, canvas.Find(pages[i]).gameObject.activeSelf, "the prefab stores Practice open");
                Assert.IsNotNull(canvas.Find($"Tabs/Tab{i}/Body/Icon").GetComponent<Image>().sprite, $"tab {i} icon");
            }

            Assert.AreEqual(3, canvas.Find("PageInstrument").GetComponentsInChildren<UiSlider>(true).Length, "angle, height, distance");
            Assert.AreEqual(4, canvas.Find("PageSound").GetComponentsInChildren<UiSlider>(true).Length, "four volume sliders (UI-06)");
            Assert.AreEqual(MarimbaPreviewLayout.MaxBars, canvas.Find("PagePractice/Preview/Marimba").childCount, "the whole marimba, up to Concert");
        }
    }
}
