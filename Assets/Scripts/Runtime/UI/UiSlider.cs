using System;
using TMPro;
using UayBalam.NeonMarimba.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// A slider (UI-06, mockup "Options"): a mono label, the value in Value pink, and a track with a Low fill and a white
    /// knob. It snaps to whole steps 0…<see cref="MaxIndex"/> of its setting (the owner maps steps to values and writes
    /// the value text with TMP's SetText formats, so nothing allocates). Dragged with the ray or a mallet.
    /// </summary>
    public sealed class UiSlider : MonoBehaviour
    {
        [SerializeField] Slider _slider;
        [SerializeField, RuntimeText] TMP_Text _value;

        public event Action<int> Changed;

        public TMP_Text ValueText => _value;

        public int Index => Mathf.RoundToInt(_slider.value);

        public int MaxIndex => Mathf.RoundToInt(_slider.maxValue);

        void Awake()
        {
            _slider.wholeNumbers = true;
            _slider.onValueChanged.AddListener(OnValueChanged);
        }

        /// <summary>Shows step <paramref name="index"/> of 0…<paramref name="maxIndex"/> without raising Changed.</summary>
        public void Show(int index, int maxIndex)
        {
            _slider.minValue = 0f;
            _slider.maxValue = Mathf.Max(1, maxIndex);
            _slider.SetValueWithoutNotify(Mathf.Clamp(index, 0, maxIndex));
        }

        void OnValueChanged(float value) => Changed?.Invoke(Mathf.RoundToInt(value));
    }
}
