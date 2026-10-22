namespace UayBalam.NeonMarimba.UI
{
    /// <summary>The button offsets from UITheme, in millimeters.</summary>
    public readonly struct ButtonMetrics
    {
        public readonly float BaseOffset;
        public readonly float HoverLift;
        public readonly float PressedBaseOffset;

        public ButtonMetrics(float baseOffset, float hoverLift, float pressedBaseOffset)
        {
            BaseOffset = baseOffset;
            HoverLift = hoverLift;
            PressedBaseOffset = pressedBaseOffset;
        }
    }

    /// <summary>How a button looks in one state (UI-11).</summary>
    public readonly struct ButtonVisualState
    {
        /// <summary>The face's vertical offset from its rest position (mm; + up).</summary>
        public readonly float FaceOffset;

        /// <summary>How far the hard base shows below the face (mm).</summary>
        public readonly float BaseOffset;

        public readonly bool BaseVisible;
        public readonly bool RingVisible;
        public readonly bool Disabled;

        public ButtonVisualState(float faceOffset, float baseOffset, bool baseVisible, bool ringVisible, bool disabled)
        {
            FaceOffset = faceOffset;
            BaseOffset = baseOffset;
            BaseVisible = baseVisible;
            RingVisible = ringVisible;
            Disabled = disabled;
        }
    }

    /// <summary>
    /// Button states (UI-11), plain C#. The base sits BaseOffset below the face at rest. Hover: the Accent ring shows
    /// and the face lifts HoverLift. Pressed: the face drops onto its base until only PressedBaseOffset shows (the
    /// view fires UiPress). Disabled: Slate, no base, no ring, not interactable.
    /// </summary>
    public static class ButtonStateModel
    {
        public static ButtonVisualState Evaluate(bool interactable, bool hovered, bool pressed, in ButtonMetrics metrics)
        {
            if (!interactable) return new ButtonVisualState(0f, 0f, false, false, true);

            if (pressed)
            {
                float drop = metrics.BaseOffset - metrics.PressedBaseOffset;
                return new ButtonVisualState(-drop, metrics.PressedBaseOffset, true, hovered, false);
            }

            if (hovered) return new ButtonVisualState(metrics.HoverLift, metrics.BaseOffset + metrics.HoverLift, true, true, false);

            return new ButtonVisualState(0f, metrics.BaseOffset, true, false, false);
        }
    }
}
