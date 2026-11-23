using System;
using TMPro;
using UayBalam.NeonMarimba.Localization;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// A − value + stepper (UI-06). Raises <see cref="Stepped"/> with −1 or +1; the owner changes the setting and writes
    /// the value text (with TMP's SetText formats, so nothing allocates) and the limits.
    /// </summary>
    public sealed class StepperControl : MonoBehaviour
    {
        [SerializeField] UiButton _minus;
        [SerializeField] UiButton _plus;
        [SerializeField, RuntimeText] TMP_Text _value;

        public event Action<int> Stepped;

        public TMP_Text ValueText => _value;

        void Awake()
        {
            _minus.onClick.AddListener(OnMinus);
            _plus.onClick.AddListener(OnPlus);
        }

        public void SetLimits(bool canDecrease, bool canIncrease)
        {
            _minus.interactable = canDecrease;
            _plus.interactable = canIncrease;
        }

        void OnMinus() => Stepped?.Invoke(-1);

        void OnPlus() => Stepped?.Invoke(+1);
    }
}
