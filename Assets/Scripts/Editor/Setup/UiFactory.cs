using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>The text roles of UI-11, each with its font size from UIConfig.</summary>
    public enum LabelRole
    {
        Title,
        Header,
        Body,
        Button,
        Label,
        Notice,
        TitleCard,
    }

    /// <summary>
    /// Builds the UI's controls (UI-01, UI-11) inside panel prefabs: panels, buttons, toggles, segmented controls,
    /// steppers, labels, tiles and notice pills. Every color and size comes from UITheme and UIConfig. Objects are found
    /// by name and updated in place, so rebuilding a prefab leaves it unchanged. No layout groups or auto-sizing: every
    /// rect is set explicitly. Everything is on the UI layer, which the controller UI ray hits.
    /// </summary>
    public sealed class UiFactory
    {
        const int UiLayer = 5;

        readonly UITheme _theme;
        readonly UIConfig _config;

        public UiFactory(UITheme theme, UIConfig config)
        {
            _theme = theme;
            _config = config;
        }

        public UITheme Theme => _theme;
        public UIConfig Config => _config;

        /// <summary>
        /// A world-space panel under <paramref name="root"/>: a "Canvas" child at CanvasScale (1 unit = 1 mm) with the
        /// tracked-device raycaster and a canvas group, and its base (PanelBaseOffset below), neon frame and fill. Controls
        /// go under the returned canvas rect. <paramref name="interactive"/> false builds no raycaster.
        /// </summary>
        public RectTransform CreatePanel(GameObject root, Vector2 size, bool interactive, bool framed = true)
        {
            SetLayer(root);
            GameObject canvasGo = SetupUtils.EnsureChild(root, "Canvas");
            RectTransform canvasRect = Rect(canvasGo, size, Vector2.zero);
            canvasRect.localScale = Vector3.one * _config.CanvasScale;

            Canvas canvas = SetupUtils.EnsureComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal |
                                              AdditionalCanvasShaderChannels.Tangent;
            canvas.sortingOrder = 0;
            SetupUtils.EnsureComponent<CanvasGroup>(canvasGo);
            if (interactive)
            {
                TrackedDeviceGraphicRaycaster raycaster = SetupUtils.EnsureComponent<TrackedDeviceGraphicRaycaster>(canvasGo);
                raycaster.ignoreReversedGraphics = true;
                raycaster.checkFor3DOcclusion = false;
                raycaster.checkFor2DOcclusion = false;
            }

            if (framed)
            {
                float frame = _theme.PanelFrameWidth;
                const float separation = UITheme.SliceSeparation;
                Rounded(canvasRect, "Base", size + Vector2.one * (2f * frame), new Vector2(0f, -_theme.PanelBaseOffset), _theme.PanelBase,
                    _theme.PanelRadius + frame + 2f * separation, false).transform.SetSiblingIndex(0);
                Rounded(canvasRect, "Frame", size + Vector2.one * (2f * frame), Vector2.zero, _theme.PanelFrame,
                    _theme.PanelRadius + frame + separation, false).transform.SetSiblingIndex(1);
                Rounded(canvasRect, "Fill", size, Vector2.zero, _theme.PanelFill, _theme.PanelRadius, interactive).transform.SetSiblingIndex(2);
            }

            return canvasRect;
        }

        /// <summary>
        /// A button (UI-11): a Ring (hover), the hard Base, and the Face with its Label, driven by UiButtonVisual. Primary and
        /// secondary styles have a base; segments and toggles are flat.
        /// </summary>
        public UiButton CreateButton(RectTransform parent, string name, string text, UiButtonStyle style, Vector2 size, Vector2 position,
            float radius = -1f, float fontSize = -1f)
        {
            if (radius < 0f) radius = _theme.ButtonRadius;
            if (fontSize < 0f) fontSize = _config.ButtonFontSize;

            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            Rect(go, size, position);
            SetLayer(go);

            float ring = _theme.HoverRingWidth;
            const float separation = UITheme.SliceSeparation;
            Image ringImage = Rounded((RectTransform)go.transform, "Ring", size + Vector2.one * (2f * ring), Vector2.zero, _theme.Accent,
                radius + ring + 2f * separation, false);
            Image baseImage = Rounded((RectTransform)go.transform, "Base", size, new Vector2(0f, -_theme.ButtonBaseOffset), _theme.SecondaryBase,
                radius + separation, false);
            Image face = Rounded((RectTransform)go.transform, "Face", size, Vector2.zero, _theme.Secondary, radius, true);
            ringImage.transform.SetSiblingIndex(0);
            baseImage.transform.SetSiblingIndex(1);
            face.transform.SetSiblingIndex(2);

            TextMeshProUGUI label = Label((RectTransform)face.transform, "Label", text, fontSize, _theme.Ink, size, Vector2.zero,
                TextAlignmentOptions.Center, false);

            UiButton button = SetupUtils.EnsureComponent<UiButton>(go);
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = face;

            UiButtonVisual visual = SetupUtils.EnsureComponent<UiButtonVisual>(go);
            SetupUtils.Wire(visual, "_theme", _theme);
            SetupUtils.WireEnum(visual, "_style", (int)style);
            SetupUtils.Wire(visual, "_face", face.rectTransform);
            SetupUtils.Wire(visual, "_faceImage", face);
            SetupUtils.Wire(visual, "_base", baseImage);
            SetupUtils.Wire(visual, "_ring", ringImage.rectTransform);
            SetupUtils.Wire(visual, "_ringImage", ringImage);
            SetupUtils.Wire(visual, "_label", label);
            SetupUtils.Wire(button, "_visual", visual);

            visual.Apply(true, false, false); // the resting look, as the prefab stores it
            ringImage.enabled = false;
            EditorUtility.SetDirty(button);
            return button;
        }

        /// <summary>A pill toggle (UI-11): ToggleSize, fully round, with a knob.</summary>
        public UiToggle CreateToggle(RectTransform parent, string name, Vector2 position)
        {
            Vector2 size = _config.ToggleSize;
            UiButton button = CreateButton(parent, name, string.Empty, UiButtonStyle.Toggle, size, position, size.y * 0.5f);
            var face = (RectTransform)button.transform.Find("Face");
            float knobSize = size.y - 12f;
            Image knob = Rounded(face, "Knob", Vector2.one * knobSize, Vector2.zero, _theme.TextPrimary, knobSize * 0.5f - UITheme.SliceSeparation, false);

            UiToggle toggle = SetupUtils.EnsureComponent<UiToggle>(button.gameObject);
            SetupUtils.Wire(toggle, "_config", _config);
            SetupUtils.Wire(toggle, "_button", button);
            SetupUtils.Wire(toggle, "_knob", knob.rectTransform);
            toggle.SetValue(false, false);
            return toggle;
        }

        /// <summary>A segmented control (UI-11): a Well track with one flat segment per label.</summary>
        public UiSegmented CreateSegmented(RectTransform parent, string name, string[] labels, Vector2 position, Vector2 segmentSize,
            float fontSize = -1f)
        {
            if (fontSize < 0f) fontSize = _config.LabelFontSize;

            const float inset = 6f;
            var trackSize = new Vector2(labels.Length * segmentSize.x + 2f * inset, segmentSize.y + 2f * inset);
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            RectTransform rect = Rect(go, trackSize, position);
            SetLayer(go);
            Rounded(rect, "Track", trackSize, Vector2.zero, _theme.Well, _theme.WellRadius, false).transform.SetSiblingIndex(0);

            var segments = new Object[labels.Length];
            float left = -trackSize.x * 0.5f + inset + segmentSize.x * 0.5f;
            for (int i = 0; i < labels.Length; i++)
            {
                segments[i] = CreateButton(rect, $"Segment{i}", labels[i], UiButtonStyle.Segment, segmentSize,
                    new Vector2(left + i * segmentSize.x, 0f), _theme.WellRadius - inset * 0.5f, fontSize);
            }

            UiSegmented segmented = SetupUtils.EnsureComponent<UiSegmented>(go);
            ScenarioSetupUtils.WireArray(segmented, "_segments", segments);
            segmented.Select(0, false);
            return segmented;
        }

        /// <summary>A − value + stepper: two secondary buttons (MinButtonSizeMm) around a value label.</summary>
        public StepperControl CreateStepper(RectTransform parent, string name, Vector2 position, float valueWidth)
        {
            float button = _config.MinButtonSizeMm;
            const float gap = 10f;
            var size = new Vector2(2f * button + valueWidth + 2f * gap, button);
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            RectTransform rect = Rect(go, size, position);
            SetLayer(go);

            UiButton minus = CreateButton(rect, "Minus", "-", UiButtonStyle.Secondary, Vector2.one * button,
                new Vector2(-size.x * 0.5f + button * 0.5f, 0f));
            UiButton plus = CreateButton(rect, "Plus", "+", UiButtonStyle.Secondary, Vector2.one * button,
                new Vector2(size.x * 0.5f - button * 0.5f, 0f));
            TextMeshProUGUI value = Label(rect, "Value", "0", _config.BodyFontSize, _theme.TextPrimary, new Vector2(valueWidth, button),
                Vector2.zero, TextAlignmentOptions.Center, false);

            StepperControl stepper = SetupUtils.EnsureComponent<StepperControl>(go);
            SetupUtils.Wire(stepper, "_minus", minus);
            SetupUtils.Wire(stepper, "_plus", plus);
            SetupUtils.Wire(stepper, "_value", value);
            return stepper;
        }

        /// <summary>A text label in one of the UI-11 roles.</summary>
        public TextMeshProUGUI CreateLabel(RectTransform parent, string name, string text, LabelRole role, Vector2 position, Vector2 size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool muted = false)
        {
            bool wrap = role == LabelRole.Body || role == LabelRole.Label;
            return Label(parent, name, text, FontSize(role), muted ? _theme.TextMuted : _theme.TextPrimary, size, position, alignment, wrap);
        }

        /// <summary>
        /// A world tile (UI-04): a Tile-style button with the world's name, a two-color swatch strip and a "NOW" tag (the
        /// tag is returned for the view to show on the current world, the name for <see cref="FitLongestWords"/>).
        /// </summary>
        public UiButton CreateTile(RectTransform parent, string name, string title, Color swatchA, Color swatchB, Vector2 position,
            out GameObject nowTag, out TextMeshProUGUI nameLabel)
        {
            Vector2 size = _config.TileSize;
            UiButton tile = CreateButton(parent, name, string.Empty, UiButtonStyle.Tile, size, position);
            var face = (RectTransform)tile.transform.Find("Face");

            nameLabel = Label(face, "Name", title, _config.LabelFontSize, _theme.TextPrimary, new Vector2(size.x - 16f, size.y * 0.5f),
                new Vector2(0f, size.y * 0.18f), TextAlignmentOptions.Center, true);

            float stripWidth = size.x - 30f;
            const float stripHeight = 26f;
            float stripY = -size.y * 0.5f + 28f;
            Rounded(face, "SwatchA", new Vector2(stripWidth * 0.5f, stripHeight), new Vector2(-stripWidth * 0.25f, stripY), swatchA, 6f, false);
            Rounded(face, "SwatchB", new Vector2(stripWidth * 0.5f, stripHeight), new Vector2(stripWidth * 0.25f, stripY), swatchB, 6f, false);

            var tagSize = new Vector2(78f, 36f);
            Image tag = Rounded(face, "Now", tagSize, new Vector2(0f, stripY + 46f), _theme.Accent, tagSize.y * 0.5f, false);
            Label(tag.rectTransform, "Text", "NOW", _config.ConsoleFontSize + 6f, _theme.Ink, tagSize, Vector2.zero, TextAlignmentOptions.Center, false);
            nowTag = tag.gameObject;
            return tile;
        }

        /// <summary>The notice pill (UI-07): a fully round neon-framed pill with the notice text, returned.</summary>
        public TextMeshProUGUI CreateNoticePill(RectTransform canvas)
        {
            Vector2 size = _config.NoticeSize;
            float frame = _theme.PanelFrameWidth * 0.5f;
            Rounded(canvas, "Frame", size + Vector2.one * (2f * frame), Vector2.zero, _theme.PanelFrame,
                size.y * 0.5f + frame + UITheme.SliceSeparation, false).transform.SetSiblingIndex(0);
            Rounded(canvas, "Fill", size, Vector2.zero, _theme.PanelFill, size.y * 0.5f, false).transform.SetSiblingIndex(1);
            return Label(canvas, "Text", "Notice", _config.NoticeFontSize, _theme.TextPrimary, size, Vector2.zero, TextAlignmentOptions.Center, false);
        }

        /// <summary>The Options tabs: a segmented control with label-sized text.</summary>
        public UiSegmented CreateTabs(RectTransform parent, string name, string[] labels, Vector2 position, Vector2 tabSize) =>
            CreateSegmented(parent, name, labels, position, tabSize, _config.LabelFontSize);

        /// <summary>
        /// Gives <paramref name="labels"/> one font size: the largest, up to their current size, at which every label's longest
        /// word fits its width (TMP otherwise breaks a word that's too long, e.g. "Bioluminescent", mid-word).
        /// </summary>
        public static void FitLongestWords(TMP_Text[] labels)
        {
            float size = float.MaxValue;
            foreach (TMP_Text label in labels)
            {
                float width = label.rectTransform.rect.width;
                size = Mathf.Min(size, label.fontSize);
                foreach (string word in label.text.Split(' '))
                {
                    float wordWidth = label.GetPreferredValues(word).x;
                    if (wordWidth > width) size = Mathf.Min(size, label.fontSize * width / wordWidth);
                }
            }

            size = Mathf.Floor(size);
            foreach (TMP_Text label in labels) label.fontSize = size;
        }

        /// <summary>A rounded rectangle from the theme's 9-slice sprite, with a corner radius in millimeters.</summary>
        public Image Rounded(RectTransform parent, string name, Vector2 size, Vector2 position, Color color, float radius, bool raycastTarget)
        {
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            Rect(go, size, position);
            SetLayer(go);
            Image image = SetupUtils.EnsureComponent<Image>(go);
            image.sprite = _theme.Rounded;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = UITheme.RadiusMultiplier(radius);
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>A radial fill ring (the calibration hold) from the theme's ring sprite.</summary>
        public Image Ring(RectTransform parent, string name, float diameter, Vector2 position, Color color, bool filled)
        {
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            Rect(go, Vector2.one * diameter, position);
            SetLayer(go);
            Image image = SetupUtils.EnsureComponent<Image>(go);
            image.sprite = _theme.Ring;
            image.color = color;
            image.raycastTarget = false;
            image.type = filled ? Image.Type.Filled : Image.Type.Simple;
            if (filled)
            {
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = true;
                image.fillAmount = 0f;
            }

            return image;
        }

        public float FontSize(LabelRole role)
        {
            switch (role)
            {
                case LabelRole.Title: return _config.TitleFontSize;
                case LabelRole.Header: return _config.HeaderFontSize;
                case LabelRole.Body: return _config.BodyFontSize;
                case LabelRole.Button: return _config.ButtonFontSize;
                case LabelRole.Notice: return _config.NoticeFontSize;
                case LabelRole.TitleCard: return _config.TitleCardFontSize;
                default: return _config.LabelFontSize;
            }
        }

        TextMeshProUGUI Label(RectTransform parent, string name, string text, float fontSize, Color color, Vector2 size, Vector2 position,
            TextAlignmentOptions alignment, bool wrap)
        {
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            Rect(go, size, position);
            SetLayer(go);
            TextMeshProUGUI label = SetupUtils.EnsureComponent<TextMeshProUGUI>(go);
            label.font = _theme.Font;
            label.fontSharedMaterial = _theme.Font.material;
            label.text = text;
            label.fontSize = fontSize;
            label.enableAutoSizing = false;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
            label.richText = false;
            return label;
        }

        static RectTransform Rect(GameObject go, Vector2 size, Vector2 position)
        {
            RectTransform rect = SetupUtils.EnsureComponent<RectTransform>(go);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.identity;
            if (go.transform.parent != null && go.transform.parent.GetComponent<RectTransform>() != null) rect.localScale = Vector3.one;
            return rect;
        }

        static void SetLayer(GameObject go) => go.layer = UiLayer;
    }
}
