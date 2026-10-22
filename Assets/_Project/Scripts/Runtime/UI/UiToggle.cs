using System;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// A pill toggle (UI-11): ToggleSize, Ok track when on and Slate when off, with a knob that slides to the on side.
    /// Pressing it flips the value and raises <see cref="Changed"/>.
    /// </summary>
    public sealed class UiToggle : MonoBehaviour
    {
        [SerializeField] UIConfig _config;
        [SerializeField] UiButton _button;
        [SerializeField] RectTransform _knob;

        public event Action<bool> Changed;

        public bool Value { get; private set; }

        void Awake()
        {
            _button.onClick.AddListener(OnClick);
        }

        /// <summary>Shows <paramref name="value"/>; raises Changed only when <paramref name="notify"/>.</summary>
        public void SetValue(bool value, bool notify)
        {
            Value = value;
            _button.Visual.Selected = value;
            float travel = (_config.ToggleSize.x - _config.ToggleSize.y) * 0.5f;
            _knob.anchoredPosition = new Vector2(value ? travel : -travel, 0f);
            if (notify) Changed?.Invoke(value);
        }

        void OnClick() => SetValue(!Value, true);
    }
}
