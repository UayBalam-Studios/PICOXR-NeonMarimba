using System;
using TMPro;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>How a button is coloured (UI-11, mockups).</summary>
    public enum UiButtonStyle
    {
        /// <summary>Low face, OnLow text, Low glow; top-left and bottom-right corners cut (Continue, Resume, Done).</summary>
        Primary,

        /// <summary>A faint Presence face and hairline, Ink text (the pause menu rows).</summary>
        Secondary,

        /// <summary>Hairline only, Soft text (Quit).</summary>
        Ghost,

        /// <summary>An option card or chip: faint Presence at rest; Low face, Low outline, glow and white text when selected.</summary>
        Card,

        /// <summary>An Options rail tab: no face at rest; like a selected card (softer outline) when selected.</summary>
        Rail,

        /// <summary>A toggle track: Presence when on with a Presence knob; faint with a grey knob when off.</summary>
        Toggle,

        /// <summary>A world card (UI-04): a dark panel face; Presence outline and glow on the current world or on hover.</summary>
        Tile,

        /// <summary>
        /// The looper's round REC (UI-08): its face, line, glow and content follow the looper's state
        /// (LooperConsoleView); the visual only lifts, drops, fades and rings it.
        /// </summary>
        Round,
    }

    /// <summary>
    /// Draws a button's state (UI-11) from <see cref="ButtonStateModel"/>: on hover the hairline goes to full Presence
    /// with a ring around it and the body lifts; pressed, it drops; disabled, the whole button fades. The body holds
    /// the glow, ring, fill, line and content, so they move together. Colours come from UITheme.
    /// </summary>
    public sealed class UiButtonVisual : MonoBehaviour
    {
        [SerializeField] UITheme _theme;
        [SerializeField] UiButtonStyle _style;
        [SerializeField] RectTransform _body;
        [SerializeField] CanvasGroup _group;
        [SerializeField] Image _fill;
        [SerializeField] Image _line;
        [Tooltip("Hover ring; none on rail tabs and toggles.")]
        [SerializeField, OptionalReference] Image _ring;
        [Tooltip("Primary buttons, cards and rail tabs.")]
        [SerializeField, OptionalReference] Image _glow;
        [Tooltip("Toggles only.")]
        [SerializeField, OptionalReference] Image _knob;
        [Tooltip("Texts that follow the state colour; the first at full opacity, the rest at SubTextAlpha.")]
        [SerializeField] TMP_Text[] _texts = Array.Empty<TMP_Text>();
        [Tooltip("Icons in the main text colour.")]
        [SerializeField] Image[] _icons = Array.Empty<Image>();

        // Serialized so the prefab stores the selection it shows: Selected skips a refresh when the value is unchanged.
        [SerializeField] bool _selected;

        bool _interactable = true;
        bool _hovered;
        bool _pressed;

        /// <summary>A selected card or rail tab, or a toggle that's on.</summary>
        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                Refresh();
            }
        }

        public void Apply(bool interactable, bool hovered, bool pressed)
        {
            _interactable = interactable;
            _hovered = hovered;
            _pressed = pressed;
            Refresh();
        }

        void Refresh()
        {
            ButtonVisualState state = ButtonStateModel.Evaluate(_interactable, _hovered, _pressed, _theme.Metrics);
            _body.anchoredPosition = new Vector2(0f, state.Offset);
            _group.alpha = state.Opacity;

            UITheme t = _theme;
            bool focus = state.Focused;
            if (_style == UiButtonStyle.Round)
            {
                if (_ring == null) return;

                _ring.color = UITheme.Fade(t.Presence, t.HoverRingAlpha);
                _ring.enabled = focus;
                return;
            }

            Color clear = UITheme.Fade(t.Presence, 0f);
            Color focusLine = t.Presence;
            Color fill, line, text;
            Color glow = clear;
            switch (_style)
            {
                case UiButtonStyle.Primary:
                    fill = t.Low;
                    line = focus ? focusLine : clear;
                    glow = UITheme.Fade(t.Low, t.PrimaryGlowAlpha);
                    text = t.OnLow;
                    break;
                case UiButtonStyle.Secondary:
                    fill = UITheme.Fade(t.Presence, t.ButtonFillAlpha);
                    line = focus ? focusLine : UITheme.Fade(t.Presence, t.ButtonLineAlpha);
                    text = t.Ink;
                    break;
                case UiButtonStyle.Ghost:
                    fill = clear;
                    line = focus ? focusLine : UITheme.Fade(t.Presence, t.GhostLineAlpha);
                    text = t.Soft;
                    break;
                case UiButtonStyle.Card:
                    fill = _selected ? UITheme.Fade(t.Low, t.SelectedFillAlpha) : UITheme.Fade(t.Presence, t.CardFillAlpha);
                    line = focus ? focusLine : _selected ? t.Low : UITheme.Fade(t.Presence, t.CardLineAlpha);
                    if (_selected) glow = UITheme.Fade(t.Low, t.GlowAlpha);
                    text = _selected ? t.Selected : t.Soft;
                    break;
                case UiButtonStyle.Rail:
                    fill = _selected ? UITheme.Fade(t.Low, t.SelectedFillAlpha) : clear;
                    line = focus ? focusLine : _selected ? UITheme.Fade(t.Low, t.RailSelectedLineAlpha) : clear;
                    if (_selected) glow = UITheme.Fade(t.Low, t.GlowAlpha);
                    text = _selected ? t.Selected : t.Soft;
                    break;
                case UiButtonStyle.Tile:
                    fill = t.Panel;
                    fill.a = UITheme.Veil(t.Panel.a);
                    line = focus || _selected ? focusLine : UITheme.Fade(t.Presence, t.CardLineAlpha);
                    if (focus || _selected) glow = UITheme.Fade(t.Presence, t.GlowAlpha);
                    text = t.Ink;
                    break;
                default: // Toggle
                    fill = UITheme.Fade(t.Presence, _selected ? t.ToggleOnFillAlpha : t.ToggleOffFillAlpha);
                    line = focus || _selected ? focusLine : UITheme.Fade(t.Presence, t.ToggleOffLineAlpha);
                    text = t.Ink;
                    if (_knob != null) _knob.color = _selected ? t.Presence : t.Label;
                    break;
            }

            _fill.color = fill;
            _line.color = line;
            if (_glow != null) _glow.color = glow;
            if (_ring != null)
            {
                _ring.color = UITheme.Fade(t.Presence, t.HoverRingAlpha);
                _ring.enabled = focus;
            }

            for (int i = 0; i < _texts.Length; i++) _texts[i].color = i == 0 ? text : UITheme.Fade(text, t.SubTextAlpha);
            foreach (Image icon in _icons) icon.color = text;
        }
    }
}
