using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.UI;
using UnityEngine;

namespace UayBalam.NeonMarimba.Localization
{
    /// <summary>
    /// The language chips (UI-18) on the safety notice and in the Options rail: English · Español · 中文, each in its own
    /// language. Pressing one saves it (<see cref="LocalizationService.Choose"/>); the chips follow the shown language.
    /// </summary>
    public sealed class LanguagePickerView : MonoBehaviour
    {
        [Tooltip("One chip per language, in GameLanguage order.")]
        [SerializeField] UiSegmented _choices;

        LocalizationService _localization;

        void Awake() => _choices.Changed += OnChosen;

        void Start()
        {
            if (!GameServices.Registry.TryGet(out _localization)) return;

            _localization.Changed += OnChanged;
            OnChanged(_localization.Current);
        }

        void OnDestroy()
        {
            if (_localization != null) _localization.Changed -= OnChanged;
        }

        void OnChosen(int index) => _localization?.Choose(Languages.FromIndex(index));

        void OnChanged(GameLanguage language) => _choices.Select(Languages.Index(language), false);
    }
}
