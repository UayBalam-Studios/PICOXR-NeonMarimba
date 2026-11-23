using System;
using TMPro;
using UayBalam.NeonMarimba.Localization;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The tour card (UI-17, mockup "Tour card"): a 920 × 150-unit strip on the Menu layer that the PanelRouter centres under
    /// the pause menu, Options or Songs while the tour runs, so its menu steps can be read where they're done — an eyebrow
    /// ("Tour · Step 9 of 12"), the step's title and what to do, Skip step and End tour. The WarmupService fills it and says
    /// when it's <see cref="Wanted"/>; text is set with TMP's SetText, so updates allocate nothing.
    /// </summary>
    public sealed class TourCardView : PanelView
    {
        [SerializeField, RuntimeText] TMP_Text _eyebrow;
        [SerializeField, RuntimeText] TMP_Text _title;
        [SerializeField, RuntimeText] TMP_Text _line;
        [SerializeField] UiButton _skipStep;
        [SerializeField] UiButton _endTour;

        public event Action SkipStepPressed;
        public event Action EndTourPressed;

        /// <summary>The tour has something to say while the menu is up.</summary>
        public bool Wanted { get; set; }

        protected override void Awake()
        {
            base.Awake();
            _skipStep.onClick.AddListener(() => SkipStepPressed?.Invoke());
            _endTour.onClick.AddListener(() => EndTourPressed?.Invoke());
        }

        /// <summary>"TOUR · STEP 9 OF 12" style: a TMP format with two whole numbers.</summary>
        public void SetEyebrow(string format, int a, int b) => _eyebrow.SetText(format, a, b);

        public void SetEyebrow(string text) => _eyebrow.SetText(text);

        public void SetTitle(string text) => _title.SetText(text);

        public void SetLine(string text) => _line.SetText(text);

        /// <summary>Skip step goes on the end card (only End tour, renamed Close, stays).</summary>
        public void SetSkipVisible(bool visible)
        {
            if (_skipStep.gameObject.activeSelf != visible) _skipStep.gameObject.SetActive(visible);
        }
    }
}
