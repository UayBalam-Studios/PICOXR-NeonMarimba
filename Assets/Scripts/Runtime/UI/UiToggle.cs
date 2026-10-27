using System;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// A toggle (UI-11): a track (ToggleSize, or the looper console's smaller one), Presence with a Presence knob on the
    /// right when on, faint with a grey knob on the left when off. Pressing it flips the value and raises
    /// <see cref="Changed"/>.
    /// </summary>
    public sealed class UiToggle : MonoBehaviour
    {
        [SerializeField] UIConfig _config;
        [SerializeField] UiButton _button;
        [SerializeField] RectTransform _knob;

        public event Action<bool> Changed;

        public bool Value { get; private set; }

        public UiButton Button => _button;

        void Awake()
        {
            _button.onClick.AddListener(OnClick);
        }

        /// <summary>Shows <paramref name="value"/>; raises Changed only when <paramref name="notify"/>.</summary>
        public void SetValue(bool value, bool notify)
        {
            Value = value;
            _button.Visual.Selected = value;
            float travel = (((RectTransform)_button.transform).sizeDelta.x - _knob.sizeDelta.x) * 0.5f - _config.ToggleInset;
            _knob.anchoredPosition = new Vector2(value ? travel : -travel, 0f);
            if (notify) Changed?.Invoke(value);
        }

        void OnClick() => SetValue(!Value, true);
    }
}
