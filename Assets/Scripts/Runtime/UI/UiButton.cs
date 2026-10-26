using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// A menu button (UI-01, UI-11): a uGUI Button whose state transitions drive <see cref="UiButtonVisual"/> (hover,
    /// pressed, disabled) and whose press plays the UiPress sound and haptic through <see cref="UiButtonFeedback"/>.
    /// Works with the ray (trigger) and with mallet poke. Visuals change only in play mode.
    /// </summary>
    public sealed class UiButton : Button
    {
        [SerializeField] UiButtonVisual _visual;

        UiButtonFeedback _feedback;

        public UiButtonVisual Visual => _visual;

        /// <summary>Pressed and still held by a pointer (poke or ray): the looper console's hold-to-CLEAR.</summary>
        public bool IsHeld => IsInteractable() && IsPressed();

        protected override void Start()
        {
            base.Start();
            if (Application.isPlaying) GameServices.Registry.TryGet(out _feedback);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!Application.isPlaying || _visual == null) return;

            bool pressed = state == SelectionState.Pressed;
            _visual.Apply(state != SelectionState.Disabled, pressed || state == SelectionState.Highlighted, pressed);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (IsInteractable() && eventData.button == PointerEventData.InputButton.Left) _feedback?.Press(eventData);
        }
    }
}
