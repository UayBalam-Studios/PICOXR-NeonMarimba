namespace UayBalam.NeonMarimba.UI
{
    /// <summary>The button state numbers from UITheme (canvas units, opacity 0–1).</summary>
    public readonly struct ButtonMetrics
    {
        public readonly float HoverLift;
        public readonly float PressedDrop;
        public readonly float DisabledOpacity;

        public ButtonMetrics(float hoverLift, float pressedDrop, float disabledOpacity)
        {
            HoverLift = hoverLift;
            PressedDrop = pressedDrop;
            DisabledOpacity = disabledOpacity;
        }
    }

    /// <summary>How a button looks in one state (UI-11).</summary>
    public readonly struct ButtonVisualState
    {
        /// <summary>The body's vertical offset from rest (canvas units; + up).</summary>
        public readonly float Offset;

        /// <summary>The Presence hairline at full opacity and the hover ring around it.</summary>
        public readonly bool Focused;

        /// <summary>The whole button's opacity.</summary>
        public readonly float Opacity;

        public readonly bool Disabled;

        public ButtonVisualState(float offset, bool focused, float opacity, bool disabled)
        {
            Offset = offset;
            Focused = focused;
            Opacity = opacity;
            Disabled = disabled;
        }
    }

    /// <summary>
    /// Button states (UI-11), plain C#. Hover: the Presence hairline at full opacity with its ring, and the body lifts
    /// HoverLift. Pressed: the body drops PressedDrop below rest (the view fires UiPress) and keeps the focus look.
    /// Disabled: DisabledOpacity, no focus, at rest.
    /// </summary>
    public static class ButtonStateModel
    {
        public static ButtonVisualState Evaluate(bool interactable, bool hovered, bool pressed, in ButtonMetrics metrics)
        {
            if (!interactable) return new ButtonVisualState(0f, false, metrics.DisabledOpacity, true);
            if (pressed) return new ButtonVisualState(-metrics.PressedDrop, true, 1f, false);
            if (hovered) return new ButtonVisualState(metrics.HoverLift, true, 1f, false);
            return new ButtonVisualState(0f, false, 1f, false);
        }
    }
}
