using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>How a button is colored (UI-11).</summary>
    public enum UiButtonStyle
    {
        /// <summary>Accent face on an AccentBase base, Ink text.</summary>
        Primary,

        /// <summary>Secondary face on a SecondaryBase base, Ink text.</summary>
        Secondary,

        /// <summary>A segment of a segmented control: flat; Accent with Ink text when selected, else clear with muted text.</summary>
        Segment,

        /// <summary>A toggle's pill track: flat; Ok when on, Slate when off.</summary>
        Toggle,

        /// <summary>A world tile: Well face on a PanelBase base, primary text.</summary>
        Tile,
    }

    /// <summary>
    /// Draws a button's state (UI-11) from <see cref="ButtonStateModel"/>: the face lifts on hover with an Accent ring,
    /// drops onto its hard base when pressed, and turns Slate with no base when disabled. Flat styles (segments, toggle
    /// tracks) don't move. Colors come from the UITheme.
    /// </summary>
    public sealed class UiButtonVisual : MonoBehaviour
    {
        [SerializeField] UITheme _theme;
        [SerializeField] UiButtonStyle _style;
        [SerializeField] RectTransform _face;
        [SerializeField] Image _faceImage;
        [SerializeField] Image _base;
        [SerializeField] RectTransform _ring;
        [SerializeField] Image _ringImage;
        [SerializeField] TMP_Text _label;

        // Serialized so the prefab stores the selection it shows: Selected skips a refresh when the value is unchanged.
        [SerializeField] bool _selected;

        bool _interactable = true;
        bool _hovered;
        bool _pressed;

        /// <summary>Selected segment or toggle on.</summary>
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
            bool flat = _style == UiButtonStyle.Segment || _style == UiButtonStyle.Toggle;

            var facePosition = new Vector2(0f, flat ? 0f : state.FaceOffset);
            _face.anchoredPosition = facePosition;
            _ring.anchoredPosition = facePosition;
            _ringImage.enabled = state.RingVisible;
            _base.enabled = !flat && state.BaseVisible;

            if (state.Disabled)
            {
                _faceImage.color = _theme.Slate;
                _label.color = _theme.SlateText;
                return;
            }

            switch (_style)
            {
                case UiButtonStyle.Primary:
                    SetColors(_theme.Accent, _theme.AccentBase, _theme.Ink);
                    break;
                case UiButtonStyle.Secondary:
                    SetColors(_theme.Secondary, _theme.SecondaryBase, _theme.Ink);
                    break;
                case UiButtonStyle.Tile:
                    SetColors(_theme.Well, _theme.PanelBase, _theme.TextPrimary);
                    break;
                case UiButtonStyle.Segment:
                    Color clear = _theme.Accent;
                    clear.a = 0f;
                    SetColors(_selected ? _theme.Accent : clear, _theme.AccentBase, _selected ? _theme.Ink : _theme.TextMuted);
                    break;
                case UiButtonStyle.Toggle:
                    SetColors(_selected ? _theme.Ok : _theme.Slate, _theme.AccentBase, _theme.TextPrimary);
                    break;
            }
        }

        void SetColors(Color face, Color baseColor, Color text)
        {
            _faceImage.color = face;
            _base.color = baseColor;
            _label.color = text;
        }
    }
}
