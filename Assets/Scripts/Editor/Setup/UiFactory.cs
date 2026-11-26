using System;
using System.Collections.Generic;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>The three typefaces of UI-11.</summary>
    public enum UiFont
    {
        /// <summary>Chakra Petch 700.</summary>
        Title,

        /// <summary>Chakra Petch 500.</summary>
        Body,

        /// <summary>IBM Plex Mono 500.</summary>
        Mono,
    }

    /// <summary>
    /// Builds the V2 UI (UI-01, UI-11) inside panel prefabs from the mockups' numbers. Every rect is placed like the
    /// mockup's CSS: from its parent's top-left corner, y down, in canvas units (1 unit = 1 mockup px). Colours, shapes
    /// and type come from UITheme and sizes from UIConfig. Objects are found by name and updated in place, so rebuilding a
    /// prefab leaves it unchanged. No layout groups; only localized texts shrink to fit (UI-18, LocalizedPanelBaker).
    /// Everything is on the UI layer, which the ray hits.
    /// UI-18: every text is a string table id (its English text, or <see cref="StringTable.Id"/> with a context) and shows
    /// in the build <see cref="Language"/>, in that language's fonts; SetupInterface.BuildPrefab builds each panel once per
    /// language so what depends on the words (a chip's width) is measured in each, and records which id each text shows.
    /// </summary>
    public sealed class UiFactory
    {
        const int UiLayer = 5;

        readonly UITheme _theme;
        readonly UIConfig _config;
        readonly LocalizationConfig _localization;
        readonly StringTable _strings;
        readonly Dictionary<TMP_Text, string> _built = new Dictionary<TMP_Text, string>();

        public UiFactory(UITheme theme, UIConfig config)
        {
            _theme = theme;
            _config = config;
            _localization = SetupLanguages.EnsureAssets();
            _strings = SetupLanguages.LoadTable(_localization);
        }

        public UITheme Theme => _theme;
        public UIConfig Config => _config;

        /// <summary>UI-18: the language this pass builds in.</summary>
        public GameLanguage Language { get; private set; } = GameLanguage.English;

        /// <summary>The string table (empty before SetupLanguages made it).</summary>
        public StringTable Strings => _strings;

        public LocalizationConfig Localization => _localization;

        /// <summary>The panels are built in every language (a string table exists).</summary>
        public bool Localizes => _localization != null && _strings.Count > 0;

        /// <summary>The texts this pass built, with the id each shows (null: not a table row).</summary>
        public IReadOnlyDictionary<TMP_Text, string> Built => _built;

        /// <summary>Starts a build pass in <paramref name="language"/>.</summary>
        public void BeginPass(GameLanguage language)
        {
            Language = language;
            _built.Clear();
        }

        /// <summary>The text of <paramref name="id"/> in the build language (its English part when it isn't a row).</summary>
        public string Tr(string id) => _strings.Get(id, Language);

        /// <summary>The width of <paramref name="id"/>'s text in the build language and face, at <paramref name="size"/>.</summary>
        public float Measure(string id, UiFont font, float size)
        {
            var go = new GameObject("Measure", typeof(RectTransform));
            try
            {
                TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
                text.font = Font(font);
                text.fontSize = size;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                return text.GetPreferredValues(Tr(id)).x;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>A button and its body, where its content goes; finish it with <see cref="Finish"/>.</summary>
        public readonly struct ButtonParts
        {
            public readonly UiButton Button;
            public readonly RectTransform Body;

            public ButtonParts(UiButton button, RectTransform body)
            {
                Button = button;
                Body = body;
            }
        }

        // ---------------------------------------------------------------- canvases and boxes

        /// <summary>
        /// A world-space canvas child "Canvas" of <paramref name="root"/>, <paramref name="size"/> units at
        /// <paramref name="scale"/> m per unit, with a canvas group and (when <paramref name="interactive"/>) the
        /// tracked-device raycaster. Content is placed from its top-left corner.
        /// </summary>
        public RectTransform CreateCanvas(GameObject root, string name, Vector2 size, float scale, bool interactive)
        {
            SetLayer(root);
            GameObject go = SetupUtils.EnsureChild(root, name);
            SetLayer(go);
            RectTransform rect = SetupUtils.EnsureComponent<RectTransform>(go);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition3D = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * scale;

            Canvas canvas = SetupUtils.EnsureComponent<Canvas>(go);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal |
                                              AdditionalCanvasShaderChannels.Tangent;
            canvas.sortingOrder = 0;
            SetupUtils.EnsureComponent<CanvasGroup>(go);
            if (interactive)
            {
                TrackedDeviceGraphicRaycaster raycaster = SetupUtils.EnsureComponent<TrackedDeviceGraphicRaycaster>(go);
                raycaster.ignoreReversedGraphics = true;
                raycaster.checkFor3DOcclusion = false;
                raycaster.checkFor2DOcclusion = false;
            }

            return rect;
        }

        /// <summary>
        /// A chamfered box: an empty rect "name" holding its Fill and Line (a quarter-chamfer hairline), with content
        /// going under the returned rect. <paramref name="cut2"/> cuts only the top-left and bottom-right corners.
        /// </summary>
        public RectTransform Box(RectTransform parent, string name, float x, float y, Vector2 size, Color fill, Color line,
            float chamfer = -1f, bool cut2 = false, bool raycast = false)
        {
            if (chamfer < 0f) chamfer = _theme.Chamfer;
            RectTransform rect = Node(parent, name, x, y, size);
            Image fillImage = Shape(rect, "Fill", cut2 ? _theme.Chamfer2 : _theme.Chamfer4, chamfer, fill, raycast);
            Image lineImage = Shape(rect, "Line", cut2 ? _theme.Chamfer2Line : _theme.Chamfer4Line, chamfer, line, false);
            fillImage.transform.SetSiblingIndex(0);
            lineImage.transform.SetSiblingIndex(1);
            return rect;
        }

        /// <summary>A panel face (Panel colour, Presence hairline) filling <paramref name="parent"/> or at a rect.</summary>
        public RectTransform Panel(RectTransform parent, string name, float x, float y, Vector2 size, float fillAlpha = -1f, float lineAlpha = -1f)
        {
            Color fill = _theme.Panel;
            if (fillAlpha >= 0f) fill.a = fillAlpha;
            fill.a = UITheme.Veil(fill.a);
            float line = lineAlpha >= 0f ? lineAlpha : _theme.PanelLineAlpha;
            return Box(parent, name, x, y, size, fill, UITheme.Fade(_theme.Presence, line), _theme.Chamfer, false, true);
        }

        /// <summary>A plain image rect (meters, rules, preview bars), optionally rounded.</summary>
        public Image Rect(RectTransform parent, string name, float x, float y, Vector2 size, Color color, float radius = 0f)
        {
            RectTransform rect = Node(parent, name, x, y, size);
            Image image = SetupUtils.EnsureComponent<Image>(rect.gameObject);
            image.sprite = radius > 0f ? _theme.Rounded : null;
            image.type = radius > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = radius > 0f ? UITheme.RadiusMultiplier(radius) : 1f;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A line icon (96 px sprite) at its mockup size.</summary>
        public Image Icon(RectTransform parent, string name, UiIcon icon, float x, float y, float size, Color color)
        {
            RectTransform rect = Node(parent, name, x, y, new Vector2(size, size));
            Image image = SetupUtils.EnsureComponent<Image>(rect.gameObject);
            image.sprite = _theme.Icon(icon);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            if (image.sprite == null) Debug.LogError($"[Setup] UITheme has no sprite for icon {icon}.");
            return image;
        }

        // ---------------------------------------------------------------- text

        /// <summary>
        /// A text in one of the UI-11 typefaces. <paramref name="upper"/> sets uppercase with the face's letter spacing
        /// (titles and mono labels); <paramref name="wrap"/> wraps within the rect.
        /// </summary>
        public TextMeshProUGUI Text(RectTransform parent, string name, string text, UiFont font, float size, Color color,
            float x, float y, Vector2 box, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft, bool upper = false,
            bool wrap = false, float spacing = float.NaN)
        {
            RectTransform rect = Node(parent, name, x, y, box);
            TextMeshProUGUI label = SetupUtils.EnsureComponent<TextMeshProUGUI>(rect.gameObject);
            TMP_FontAsset asset = Font(font);
            label.font = asset;
            label.fontSharedMaterial = asset.material;
            bool row = _strings.Contains(text);
            label.text = row ? _strings.Get(text, Language) : StringTable.EnglishOf(text);
            _built[label] = row ? text : null;
            label.fontSize = size;
            label.enableAutoSizing = false;
            label.fontStyle = upper ? FontStyles.UpperCase : FontStyles.Normal;
            label.characterSpacing = !float.IsNaN(spacing) ? spacing : upper ? (font == UiFont.Mono ? _theme.MonoSpacing : _theme.TitleSpacing) : 0f;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
            label.richText = false;
            return label;
        }

        /// <summary>A mono section label (NOTE LABELS, KEY, …) in the Label colour.</summary>
        public TextMeshProUGUI SectionLabel(RectTransform parent, string name, string text, float x, float y, float width = 430f) =>
            Text(parent, name, text, UiFont.Mono, 15f, _theme.Label, x, y, new Vector2(width, 19f), TextAlignmentOptions.TopLeft, true);

        /// <summary>A hint chip (TRIGGER, MENU): bold small caps on a tinted or outlined chip.</summary>
        public TextMeshProUGUI HintChip(RectTransform parent, string name, string text, float x, float y, Vector2 size, Color textColor,
            Color fill, Color line)
        {
            RectTransform chip = Box(parent, name, x, y, size, fill, line, 4f);
            return Text(chip, "Text", text, UiFont.Title, 13f, textColor, 0f, 0f, size, TextAlignmentOptions.Center, false, false, 8f);
        }

        /// <summary>A mono tag (DEFAULT) on a Presence chip.</summary>
        public void Tag(RectTransform parent, string name, string text, float x, float y, Vector2 size)
        {
            RectTransform chip = Box(parent, name, x, y, size, UITheme.Fade(_theme.Presence, _theme.TagFillAlpha), UITheme.Fade(_theme.Presence, 0f), 4f);
            Text(chip, "Text", text, UiFont.Mono, 11f, _theme.Tag, 0f, 0f, size, TextAlignmentOptions.Center, true, false, 8f);
        }

        // ---------------------------------------------------------------- buttons

        /// <summary>
        /// A button (UI-11): Glow (primary, cards, rail), Ring (hover), Fill (the raycast target) and Line under a Body that
        /// lifts and drops; content goes under <see cref="ButtonParts.Body"/>. A canvas group fades it when disabled.
        /// </summary>
        public ButtonParts Button(RectTransform parent, string name, UiButtonStyle style, float x, float y, Vector2 size)
        {
            RectTransform root = Node(parent, name, x, y, size);
            SetupUtils.EnsureComponent<CanvasGroup>(root.gameObject);
            RectTransform body = Stretch(root, "Body", 0f);

            bool primary = style == UiButtonStyle.Primary;
            bool tile = style == UiButtonStyle.Tile;
            bool cut2 = primary || tile;
            float chamfer = primary ? _theme.ButtonChamfer : tile ? _theme.TileChamfer : _theme.Chamfer;
            bool glow = primary || tile || style == UiButtonStyle.Card || style == UiButtonStyle.Rail;
            bool ring = style != UiButtonStyle.Rail && style != UiButtonStyle.Toggle;

            Image glowImage = null;
            if (glow)
            {
                RectTransform glowRect = Stretch(body, "Glow", -_theme.GlowSize);
                glowImage = SetupUtils.EnsureComponent<Image>(glowRect.gameObject);
                glowImage.sprite = cut2 ? _theme.Glow2 : _theme.Glow;
                glowImage.type = Image.Type.Sliced;
                glowImage.fillCenter = false;
                glowImage.pixelsPerUnitMultiplier = UITheme.GlowMultiplier(_theme.GlowSize);
                glowImage.raycastTarget = false;
            }

            Image ringImage = null;
            if (ring)
            {
                RectTransform ringRect = Stretch(body, "Ring", -_theme.HoverRing);
                ringImage = SetupUtils.EnsureComponent<Image>(ringRect.gameObject);
                float ringChamfer = _theme.HoverRing * 4f; // its line is a quarter of the chamfer: the ring's width
                ringImage.sprite = cut2 ? _theme.Chamfer2Line : _theme.Chamfer4Line;
                ringImage.type = Image.Type.Sliced;
                ringImage.pixelsPerUnitMultiplier = UITheme.ChamferMultiplier(ringChamfer);
                ringImage.raycastTarget = false;
                ringImage.enabled = false;
            }

            Image fill = Shape(body, "Fill", cut2 ? _theme.Chamfer2 : _theme.Chamfer4, chamfer, Color.clear, true);
            Image line = Shape(body, "Line", cut2 ? _theme.Chamfer2Line : _theme.Chamfer4Line, chamfer, Color.clear, false);
            int order = 0;
            if (glowImage != null) glowImage.transform.SetSiblingIndex(order++);
            if (ringImage != null) ringImage.transform.SetSiblingIndex(order++);
            fill.transform.SetSiblingIndex(order++);
            line.transform.SetSiblingIndex(order);

            UiButton button = SetupUtils.EnsureComponent<UiButton>(root.gameObject);
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = fill;

            UiButtonVisual visual = SetupUtils.EnsureComponent<UiButtonVisual>(root.gameObject);
            SetupUtils.Wire(visual, "_theme", _theme);
            SetupUtils.WireEnum(visual, "_style", (int)style);
            SetupUtils.Wire(visual, "_body", body);
            SetupUtils.Wire(visual, "_group", root.GetComponent<CanvasGroup>());
            SetupUtils.Wire(visual, "_fill", fill);
            SetupUtils.Wire(visual, "_line", line);
            SetupUtils.Wire(visual, "_ring", ringImage);
            SetupUtils.Wire(visual, "_glow", glowImage);
            SetupUtils.Wire(button, "_visual", visual);
            return new ButtonParts(button, body);
        }

        /// <summary>Wires the texts and icons that follow the button's state colour and stores its resting look.</summary>
        public UiButton Finish(ButtonParts parts, TMP_Text[] texts, Image[] icons = null)
        {
            UiButtonVisual visual = parts.Button.Visual;
            ScenarioSetupUtils.WireArray(visual, "_texts", texts ?? Array.Empty<Object>());
            ScenarioSetupUtils.WireArray(visual, "_icons", icons ?? Array.Empty<Object>());
            visual.Apply(true, false, false);
            EditorUtility.SetDirty(parts.Button);
            return parts.Button;
        }

        /// <summary>A button with one centered label (Continue, Done, cards with only a title).</summary>
        public UiButton LabelButton(RectTransform parent, string name, UiButtonStyle style, string text, float x, float y, Vector2 size,
            float fontSize, UiFont font = UiFont.Title)
        {
            ButtonParts parts = Button(parent, name, style, x, y, size);
            TextMeshProUGUI label = Text(parts.Body, "Label", text, font, fontSize, Color.white, 0f, 0f, size, TextAlignmentOptions.Center);
            return Finish(parts, new TMP_Text[] { label });
        }

        /// <summary>
        /// An option card (UI-06): a bold title with an optional subtitle and note, centered (<paramref name="left"/>
        /// false) or from the left like the size cards; positions are the mockup's.
        /// </summary>
        public UiButton Card(RectTransform parent, string name, float x, float y, Vector2 size, string title, float titleSize,
            string sub = null, float subSize = 13f, string note = null, float noteSize = 14f, bool left = false)
        {
            ButtonParts parts = Button(parent, name, UiButtonStyle.Card, x, y, size);
            var texts = new System.Collections.Generic.List<TMP_Text>();
            TextAlignmentOptions align = left ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            float padding = left ? 21f : 0f;
            float width = size.x - 2f * padding;
            float titleHeight = titleSize * 1.3f;
            float subHeight = sub != null ? subSize * 1.35f : 0f;
            float noteHeight = note != null ? noteSize * 1.3f : 0f;
            float gap = left ? 4f : 2f;
            float total = titleHeight + (sub != null ? gap + subHeight : 0f) + (note != null ? gap + noteHeight : 0f);
            float top = (size.y - total) * 0.5f;
            texts.Add(Text(parts.Body, "Title", title, UiFont.Title, titleSize, Color.white, padding, top, new Vector2(width, titleHeight), align));
            top += titleHeight + gap;
            if (sub != null)
            {
                texts.Add(Text(parts.Body, "Sub", sub, UiFont.Body, subSize, Color.white, padding, top, new Vector2(width, subHeight), align));
                top += subHeight + gap;
            }

            if (note != null) texts.Add(Text(parts.Body, "Note", note, UiFont.Body, noteSize, Color.white, padding, top, new Vector2(width, noteHeight), align));
            return Finish(parts, texts.ToArray());
        }

        /// <summary>A group of buttons (cards, chips or rail tabs) of which one is selected.</summary>
        public UiSegmented Group(RectTransform parent, string name, Func<RectTransform, int, UiButton> build, int count)
        {
            RectTransform rect = Stretch(parent, name, 0f);
            var buttons = new Object[count];
            for (int i = 0; i < count; i++) buttons[i] = build(rect, i);
            UiSegmented group = SetupUtils.EnsureComponent<UiSegmented>(rect.gameObject);
            ScenarioSetupUtils.WireArray(group, "_segments", buttons);
            group.Select(0, false);
            return group;
        }

        /// <summary>A toggle (UI-11): ToggleSize, its knob a circle sliding to the on side.</summary>
        public UiToggle Toggle(RectTransform parent, string name, float x, float y) => Toggle(parent, name, x, y, _config.ToggleSize, _config.ToggleKnob);

        /// <summary>A toggle of another size (the looper console's), its knob a circle of <paramref name="knob"/> units.</summary>
        public UiToggle Toggle(RectTransform parent, string name, float x, float y, Vector2 size, float knob)
        {
            ButtonParts parts = Button(parent, name, UiButtonStyle.Toggle, x, y, size);
            Image knobImage = Rect(parts.Body, "Knob", 0f, 0f, new Vector2(knob, knob), Color.white, knob * 0.5f);
            RectTransform knobRect = knobImage.rectTransform;
            knobRect.anchorMin = knobRect.anchorMax = knobRect.pivot = new Vector2(0.5f, 0.5f); // UiToggle slides it from the center
            SetupUtils.Wire(parts.Button.Visual, "_knob", knobImage);
            Finish(parts, Array.Empty<TMP_Text>());

            UiToggle toggle = SetupUtils.EnsureComponent<UiToggle>(parts.Button.gameObject);
            SetupUtils.Wire(toggle, "_config", _config);
            SetupUtils.Wire(toggle, "_button", parts.Button);
            SetupUtils.Wire(toggle, "_knob", knobImage.rectTransform);
            toggle.SetValue(false, false);
            return toggle;
        }

        /// <summary>The parts of a round button whose colours its view sets (the looper's REC).</summary>
        public readonly struct RoundParts
        {
            public readonly UiButton Button;
            public readonly RectTransform Body;
            public readonly CanvasGroup Dim;
            public readonly Image Glow;
            public readonly Image Fill;
            public readonly Image Line;

            public RoundParts(UiButton button, RectTransform body, CanvasGroup dim, Image glow, Image fill, Image line)
            {
                Button = button;
                Body = body;
                Dim = dim;
                Glow = glow;
                Fill = fill;
                Line = line;
            }
        }

        /// <summary>
        /// A round button (UI-08 REC, <see cref="UiButtonStyle.Round"/>), <paramref name="diameter"/> units: Glow, a hover
        /// Ring, Fill (the raycast target) and Line under a Body with its own canvas group (the view dims it); content goes
        /// under the Body. Its colours belong to its view; the visual lifts, drops and rings it.
        /// </summary>
        public RoundParts RoundButton(RectTransform parent, string name, float x, float y, float diameter)
        {
            RectTransform root = Node(parent, name, x, y, new Vector2(diameter, diameter));
            SetupUtils.EnsureComponent<CanvasGroup>(root.gameObject);
            RectTransform body = Stretch(root, "Body", 0f);
            CanvasGroup dim = SetupUtils.EnsureComponent<CanvasGroup>(body.gameObject);

            Image glow = Circle(body, "Glow", -_theme.GlowSize, _theme.GlowRound, false);
            Image ring = Circle(body, "Ring", -_theme.HoverRing, _theme.RoundLine, false);
            ring.enabled = false;
            Image fill = Circle(body, "Fill", 0f, _theme.Rounded, true);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = UITheme.RadiusMultiplier(diameter * 0.5f);
            Image line = Circle(body, "Line", 0f, _theme.RoundLine, false);
            glow.transform.SetSiblingIndex(0);
            ring.transform.SetSiblingIndex(1);
            fill.transform.SetSiblingIndex(2);
            line.transform.SetSiblingIndex(3);

            UiButton button = SetupUtils.EnsureComponent<UiButton>(root.gameObject);
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = fill;

            UiButtonVisual visual = SetupUtils.EnsureComponent<UiButtonVisual>(root.gameObject);
            SetupUtils.Wire(visual, "_theme", _theme);
            SetupUtils.WireEnum(visual, "_style", (int)UiButtonStyle.Round);
            SetupUtils.Wire(visual, "_body", body);
            SetupUtils.Wire(visual, "_group", root.GetComponent<CanvasGroup>());
            SetupUtils.Wire(visual, "_fill", fill);
            SetupUtils.Wire(visual, "_line", line);
            SetupUtils.Wire(visual, "_ring", ring);
            SetupUtils.Wire(visual, "_glow", glow);
            SetupUtils.Wire(button, "_visual", visual);
            ScenarioSetupUtils.WireArray(visual, "_texts", Array.Empty<Object>());
            ScenarioSetupUtils.WireArray(visual, "_icons", Array.Empty<Object>());
            EditorUtility.SetDirty(button);
            return new RoundParts(button, body, dim, glow, fill, line);
        }

        /// <summary>
        /// An invisible raycast target (UI-01) centered on <paramref name="control"/>, <paramref name="size"/> units: widens
        /// a small control's poke and ray target. Placed first, under the control's root, so it doesn't lift with the body.
        /// </summary>
        public UiHitArea HitArea(RectTransform control, Vector2 size)
        {
            Vector2 own = control.sizeDelta;
            RectTransform rect = Node(control, "HitArea", (own.x - size.x) * 0.5f, (own.y - size.y) * 0.5f, size);
            rect.SetSiblingIndex(0);
            UiHitArea area = SetupUtils.EnsureComponent<UiHitArea>(rect.gameObject);
            area.raycastTarget = true;
            return area;
        }

        /// <summary>
        /// A slider (UI-06, mockup): the mono label and the pink value above a 6-unit Presence track with a Low fill and a
        /// 28-unit white knob, in a 44-unit hit area, <paramref name="width"/> wide, from (x, y) = the label's top-left.
        /// </summary>
        public UiSlider Slider(RectTransform parent, string name, string label, float x, float y, float width)
        {
            RectTransform root = Node(parent, name, x, y, new Vector2(width, 75f));
            SectionLabel(root, "Label", label, 0f, 3f, width * 0.7f);
            TextMeshProUGUI value = Text(root, "Value", "0", UiFont.Title, 18f, _theme.Value, width - 120f, 0f, new Vector2(120f, 23f),
                TextAlignmentOptions.TopRight);

            RectTransform area = Node(root, "Track", 0f, 31f, new Vector2(width, 44f));
            Image hit = SetupUtils.EnsureComponent<Image>(area.gameObject);
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;
            Rect(area, "Rail", 0f, 19f, new Vector2(width, 6f), UITheme.Fade(_theme.Presence, _theme.TrackAlpha), 3f);

            RectTransform fillArea = Node(area, "FillArea", 0f, 19f, new Vector2(width, 6f));
            Image fill = Rect(fillArea, "Fill", 0f, 0f, new Vector2(0f, 6f), _theme.Low, 3f);
            RectTransform handleArea = Node(area, "HandleArea", 0f, 0f, new Vector2(width, 44f));
            RectTransform handle = Node(handleArea, "Handle", 0f, 0f, new Vector2(28f, 28f));
            Image glow = Rect(handle, "Glow", -6f, -6f, new Vector2(40f, 40f), UITheme.Fade(_theme.Low, 0.35f), 20f);
            Image knob = Rect(handle, "Knob", 0f, 0f, new Vector2(28f, 28f), Color.white, 14f);
            glow.transform.SetSiblingIndex(0);
            knob.transform.SetSiblingIndex(1);

            // uGUI's Slider drives the fill's and handle's anchors along x; their parents span the track.
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            fill.rectTransform.anchoredPosition = Vector2.zero;
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(28f, 28f - 44f); // the Slider stretches it over the 44-unit area: 28 tall
            handle.anchoredPosition = Vector2.zero;

            Slider slider = SetupUtils.EnsureComponent<Slider>(area.gameObject);
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.targetGraphic = knob;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.wholeNumbers = true;
            slider.minValue = 0f;
            slider.maxValue = 10f;
            slider.SetValueWithoutNotify(0f);

            UiSlider control = SetupUtils.EnsureComponent<UiSlider>(root.gameObject);
            SetupUtils.Wire(control, "_slider", slider);
            SetupUtils.Wire(control, "_value", value);
            return control;
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>The face of <paramref name="font"/> in the build language (UI-18: Chinese has its own).</summary>
        public TMP_FontAsset Font(UiFont font) => LanguageFont(Language, font) ??
                                                  (font == UiFont.Title ? _theme.TitleFont : font == UiFont.Mono ? _theme.MonoFont : _theme.BodyFont);

        /// <summary><paramref name="language"/>'s own face for <paramref name="font"/>, null when it uses UI-11's.</summary>
        public TMP_FontAsset LanguageFont(GameLanguage language, UiFont font)
        {
            if (_localization == null) return null;

            foreach (LocalizationConfig.FontSet set in _localization.Fonts)
            {
                if (set.Language != language) continue;

                return font == UiFont.Title ? set.Title : font == UiFont.Mono ? set.Mono : set.Body;
            }

            return null;
        }

        /// <summary>
        /// UI-18: the language chips — English · Español · 中文, each in its own language (and 中文 always in its Chinese
        /// face) — as option cards in a row from (x, y), with the picker that saves the choice.
        /// </summary>
        public UiSegmented LanguageChips(RectTransform parent, string name, float x, float y, Vector2 chip, float gap, float fontSize)
        {
            RectTransform node = Node(parent, name, x, y, new Vector2(Languages.Count * chip.x + (Languages.Count - 1) * gap, chip.y));
            UiSegmented group = Group(node, "Chips", (rect, i) =>
            {
                GameLanguage language = Languages.FromIndex(i);
                UiButton button = Card(rect, $"Lang{i}", i * (chip.x + gap), 0f, chip, Languages.Endonym(language), fontSize);
                TMP_FontAsset own = LanguageFont(language, UiFont.Title);
                if (own != null)
                {
                    TMP_Text label = button.transform.Find("Body/Title").GetComponent<TMP_Text>();
                    label.font = own;
                    label.fontSharedMaterial = own.material;
                }

                return button;
            }, Languages.Count);
            LanguagePickerView picker = SetupUtils.EnsureComponent<LanguagePickerView>(node.gameObject);
            SetupUtils.Wire(picker, "_choices", group);
            return group;
        }

        /// <summary>An empty rect at (x, y) from the parent's top-left, y down.</summary>
        public static RectTransform Node(RectTransform parent, string name, float x, float y, Vector2 size)
        {
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            SetLayer(go);
            RectTransform rect = SetupUtils.EnsureComponent<RectTransform>(go);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition3D = new Vector3(x, -y, 0f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return rect;
        }

        /// <summary>A rect filling its parent, grown by -<paramref name="inset"/> on every side.</summary>
        public static RectTransform Stretch(RectTransform parent, string name, float inset)
        {
            GameObject go = SetupUtils.EnsureChild(parent.gameObject, name);
            SetLayer(go);
            RectTransform rect = SetupUtils.EnsureComponent<RectTransform>(go);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            rect.anchoredPosition3D = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return rect;
        }

        static Image Circle(RectTransform parent, string name, float inset, Sprite sprite, bool raycast)
        {
            RectTransform rect = Stretch(parent, name, inset);
            Image image = SetupUtils.EnsureComponent<Image>(rect.gameObject);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = Color.clear;
            image.raycastTarget = raycast;
            return image;
        }

        Image Shape(RectTransform parent, string name, Sprite sprite, float chamfer, Color color, bool raycast)
        {
            RectTransform rect = Stretch(parent, name, 0f);
            Image image = SetupUtils.EnsureComponent<Image>(rect.gameObject);
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = UITheme.ChamferMultiplier(chamfer);
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static void SetLayer(GameObject go) => go.layer = UiLayer;
    }
}
